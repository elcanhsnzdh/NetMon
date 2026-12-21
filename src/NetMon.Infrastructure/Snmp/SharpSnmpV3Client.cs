using System.Net;
using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;
using Lextm.SharpSnmpLib.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Enums;
using NetMon.Core.Exceptions;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using SnmpException = NetMon.Core.Exceptions.SnmpException;

namespace NetMon.Infrastructure.Snmp;

/// <summary>
/// SharpSnmpLib ile SNMPv3 (USM) istemcisi: noAuthNoPriv, authNoPriv ve authPriv seviyeleri.
/// Her denemede önce motor keşfi (discovery) yapılır, sonra istek yetkilendirilip/şifrelenip gönderilir.
/// Kimlik parolaları loglanmaz.
/// </summary>
public class SharpSnmpV3Client(IOptions<SnmpOptions> options, ILogger<SharpSnmpV3Client> logger) : ISnmpClient
{
    private readonly SnmpOptions _options = options.Value;

    public bool Supports(SnmpVersion version) => version == SnmpVersion.V3;

    public async Task<IReadOnlyList<SnmpVarBind>> GetAsync(SnmpTarget target, IEnumerable<string> oids, CancellationToken ct)
    {
        var variables = oids.Select(o => new Variable(SnmpHelpers.ParseOid(o))).ToList();
        var result = await ExecuteAsync(target, async (endpoint, user, privacy, report, token) =>
        {
            var request = new GetRequestMessage(VersionCode.V3, Messenger.NextMessageId, Messenger.NextRequestId,
                user, OctetString.Empty, variables, privacy, Messenger.MaxMessageSize, report);
            return await SendAsync(request, endpoint, privacy, token);
        }, ct);

        return result.Where(v => !SnmpHelpers.IsMissing(v)).Select(SnmpHelpers.ToVarBind).ToList();
    }

    public async Task<IReadOnlyList<SnmpVarBind>> WalkAsync(SnmpTarget target, string rootOid, CancellationToken ct)
    {
        var root = SnmpHelpers.ParseOid(rootOid);
        var list = new List<Variable>();
        await ExecuteAsync(target, async (endpoint, user, privacy, report, token) =>
        {
            list.Clear(); // yeniden denemede kısmi sonuçları at
            await Messenger.BulkWalkAsync(VersionCode.V3, endpoint, user, OctetString.Empty, root, list,
                Math.Max(1, _options.BulkMaxRepetitions), WalkMode.WithinSubtree, privacy, report, token);
            return list;
        }, ct);

        return list.Take(_options.MaxWalkResults).Select(SnmpHelpers.ToVarBind).ToList();
    }

    public async Task SetAsync(SnmpTarget target, IEnumerable<SnmpSetValue> values, CancellationToken ct)
    {
        var variables = values.Select(v => new Variable(SnmpHelpers.ParseOid(v.Oid), SnmpHelpers.ToData(v.Type, v.Value))).ToList();
        await ExecuteAsync(target, async (endpoint, user, privacy, report, token) =>
        {
            var request = new SetRequestMessage(VersionCode.V3, Messenger.NextMessageId, Messenger.NextRequestId,
                user, OctetString.Empty, variables, privacy, Messenger.MaxMessageSize, report);
            return await SendAsync(request, endpoint, privacy, token);
        }, ct);
    }

    private async Task<IList<Variable>> ExecuteAsync(
        SnmpTarget target,
        Func<IPEndPoint, OctetString, IPrivacyProvider, ISnmpMessage, CancellationToken, Task<IList<Variable>>> action,
        CancellationToken ct)
    {
        if (!Supports(target.Version))
            throw new SnmpException($"SNMP {target.Version} bu istemci tarafından desteklenmiyor.");

        // Geçersiz yapılandırma ağa çıkmadan reddedilir
        var privacy = BuildPrivacy(target);
        var user = new OctetString(target.V3Username!);
        var endpoint = await SnmpHelpers.ResolveEndpointAsync(target, _options, ct);

        return await SnmpHelpers.RetryAsync(target, _options, logger, async token =>
        {
            var discovery = Messenger.GetNextDiscovery(SnmpType.GetRequestPdu);
            var report = await discovery.GetResponseAsync(endpoint, token);
            return await action(endpoint, user, privacy, report, token);
        }, ct);
    }

    /// <summary>İsteği gönderir; cevaptaki hata durumunu ve Report PDU'yu (yanlış kullanıcı/parola) anlamlı hataya çevirir.</summary>
    private static async Task<IList<Variable>> SendAsync(ISnmpMessage request, IPEndPoint endpoint, IPrivacyProvider privacy, CancellationToken ct)
    {
        var reply = await request.GetResponseAsync(endpoint, ct);
        var pdu = reply.Pdu();
        if (pdu.TypeCode == SnmpType.ReportPdu)
            throw new SnmpException("SNMPv3 kimlik doğrulaması reddedildi (kullanıcı adı, protokol veya parola hatalı olabilir).");
        if (pdu.ErrorStatus.ToInt32() != 0)
            throw new SnmpException($"SNMP hata yanıtı: {ErrorCodeName(pdu.ErrorStatus.ToInt32())} (indeks {pdu.ErrorIndex.ToInt32()})");
        return pdu.Variables;
    }

    private static string ErrorCodeName(int code) => Enum.IsDefined(typeof(ErrorCode), code) ? ((ErrorCode)code).ToString() : code.ToString();

    // MD5/SHA-1/DES kütüphanede "güvensiz" işaretlidir; ancak mevcut ağ cihazlarının çoğu yalnızca bunları sunar.
    // Seçim kullanıcıya bırakılmıştır, bu yüzden uyarı yalnızca bu yöntemde bilinçli olarak susturulur.
#pragma warning disable CS0618
    /// <summary>Hedefin v3 ayarlarından yetkilendirme/gizlilik sağlayıcısını kurar ve tutarlılığı doğrular.</summary>
    internal static IPrivacyProvider BuildPrivacy(SnmpTarget target)
    {
        if (string.IsNullOrWhiteSpace(target.V3Username))
            throw new InvalidRequestException("SNMPv3 için kullanıcı adı zorunludur.");

        var authProto = target.AuthProtocol ?? AuthProtocol.None;
        var privProto = target.PrivProtocol ?? PrivProtocol.None;

        if (privProto != PrivProtocol.None && authProto == AuthProtocol.None)
            throw new InvalidRequestException("SNMPv3 gizlilik (şifreleme) için kimlik doğrulama protokolü de seçilmelidir.");

        IAuthenticationProvider auth = DefaultAuthenticationProvider.Instance;
        if (authProto != AuthProtocol.None)
        {
            // RFC 3414: USM parolaları en az 8 karakter olmalıdır
            RequirePassword(target.AuthPassword, "Kimlik doğrulama");
            var phrase = new OctetString(target.AuthPassword!);
            auth = authProto switch
            {
                AuthProtocol.MD5 => new MD5AuthenticationProvider(phrase),
                AuthProtocol.SHA1 => new SHA1AuthenticationProvider(phrase),
                AuthProtocol.SHA256 => new SHA256AuthenticationProvider(phrase),
                AuthProtocol.SHA384 => new SHA384AuthenticationProvider(phrase),
                AuthProtocol.SHA512 => new SHA512AuthenticationProvider(phrase),
                _ => throw new InvalidRequestException($"Desteklenmeyen kimlik doğrulama protokolü: {authProto}")
            };
        }

        if (privProto == PrivProtocol.None)
            return new DefaultPrivacyProvider(auth);

        RequirePassword(target.PrivPassword, "Gizlilik");
        var privPhrase = new OctetString(target.PrivPassword!);
        return privProto switch
        {
            PrivProtocol.DES => new DESPrivacyProvider(privPhrase, auth),
            PrivProtocol.AES128 => new AESPrivacyProvider(privPhrase, auth),
            PrivProtocol.AES192 => new AES192PrivacyProvider(privPhrase, auth),
            PrivProtocol.AES256 => new AES256PrivacyProvider(privPhrase, auth),
            _ => throw new InvalidRequestException($"Desteklenmeyen gizlilik protokolü: {privProto}")
        };
    }

#pragma warning restore CS0618

    private static void RequirePassword(string? password, string label)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
            throw new InvalidRequestException($"{label} parolası en az 8 karakter olmalıdır.");
    }
}
