using System.Net;
using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;
using Microsoft.Extensions.Logging;
using NetMon.Core.Exceptions;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using SnmpException = NetMon.Core.Exceptions.SnmpException;

namespace NetMon.Infrastructure.Snmp;

/// <summary>v1/v2c ve v3 istemcilerinin ortak yardımcıları: adres çözümleme, OID/değer dönüşümü, timeout + retry.</summary>
internal static class SnmpHelpers
{
    public static async Task<IPEndPoint> ResolveEndpointAsync(SnmpTarget target, SnmpOptions options, CancellationToken ct)
    {
        var address = await ResolveAsync(target.Address, ct);
        return new IPEndPoint(address, target.Port > 0 ? target.Port : options.Port);
    }

    /// <summary>İşlemi her deneme için ayrı zaman aşımı ile çalıştırır; hepsi başarısız olursa SnmpException fırlatır.</summary>
    public static async Task<T> RetryAsync<T>(
        SnmpTarget target, SnmpOptions options, ILogger logger,
        Func<CancellationToken, Task<T>> action, CancellationToken ct)
    {
        var attempts = Math.Max(0, options.Retries) + 1;
        Exception? last = null;

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(options.TimeoutMs);
            try
            {
                return await action(timeoutCts.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                last = new System.TimeoutException("SNMP isteği zaman aşımına uğradı.");
            }
            catch (Lextm.SharpSnmpLib.Messaging.ErrorException ex)
            {
                // Ajan yanıt verdi ama işlemi reddetti (yetki/yazılamaz vb.); tekrar denemek anlamsızdır.
                var pdu = ex.Body?.Pdu();
                if (pdu is null) throw new SnmpException("SNMP hata yanıtı alındı.", ex);
                throw new SnmpException($"SNMP hata yanıtı: {pdu.ErrorStatus.ToErrorCode()} (indeks {pdu.ErrorIndex.ToInt32()})", ex);
            }
            catch (Exception ex) when (ex is Lextm.SharpSnmpLib.SnmpException or Lextm.SharpSnmpLib.Messaging.TimeoutException
                                           or System.Net.Sockets.SocketException
                                           or Lextm.SharpSnmpLib.Security.DecryptionException)
            {
                last = ex;
            }

            logger.LogDebug("SNMP denemesi başarısız ({Attempt}/{Max}) hedef={Target}", attempt, attempts, target);
        }

        throw new SnmpException($"{target} cihazına SNMP ile ulaşılamadı: {last?.Message}", last);
    }

    private static async Task<IPAddress> ResolveAsync(string host, CancellationToken ct)
    {
        if (IPAddress.TryParse(host, out var ip)) return ip;
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(host, ct);
            return addresses.FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                   ?? addresses.First();
        }
        catch (System.Net.Sockets.SocketException ex)
        {
            throw new SnmpException($"Ana makine adı çözümlenemedi: {host}", ex);
        }
    }

    public static ObjectIdentifier ParseOid(string oid)
    {
        try { return new ObjectIdentifier(oid.Trim().TrimStart('.')); }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            throw new InvalidRequestException($"Geçersiz OID: {oid}");
        }
    }

    public static ISnmpData ToData(string type, string value)
    {
        try
        {
            return type.Trim().ToLowerInvariant() switch
            {
                "integer" or "integer32" => new Integer32(int.Parse(value)),
                "octetstring" or "string" => new OctetString(value),
                "ipaddress" => new IP(IPAddress.Parse(value).GetAddressBytes()),
                "objectidentifier" or "oid" => new ObjectIdentifier(value),
                "counter32" => new Counter32(uint.Parse(value)),
                "gauge32" or "unsigned32" => new Gauge32(uint.Parse(value)),
                "timeticks" => new TimeTicks(uint.Parse(value)),
                _ => throw new InvalidRequestException($"Desteklenmeyen SNMP değer tipi: {type}")
            };
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or ArgumentException)
        {
            throw new InvalidRequestException($"'{value}' değeri {type} tipine çevrilemedi.");
        }
    }

    public static bool IsMissing(Variable v) =>
        v.Data.TypeCode is SnmpType.NoSuchObject or SnmpType.NoSuchInstance or SnmpType.EndOfMibView;

    public static SnmpVarBind ToVarBind(Variable v)
    {
        var value = v.Data switch
        {
            Integer32 i => i.ToInt32().ToString(),
            Counter32 c => c.ToUInt32().ToString(),
            Gauge32 g => g.ToUInt32().ToString(),
            TimeTicks t => t.ToUInt32().ToString(),
            Counter64 c64 => c64.ToUInt64().ToString(),
            _ => v.Data.ToString() ?? string.Empty
        };
        return new SnmpVarBind(v.Id.ToString(), v.Data.TypeCode.ToString(), value);
    }
}
