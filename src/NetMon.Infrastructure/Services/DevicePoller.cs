using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Core.Exceptions;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

/// <summary>Bir cihazı yoklar: erişilebilirlik, sistem/arayüz metrikleri ve alarm kuralı OID'leri.</summary>
public class DevicePoller(
    NetMonDbContext db,
    ISnmpClientFactory clients,
    IOptions<SnmpOptions> options,
    ILogger<DevicePoller> logger) : IDevicePoller
{
    private readonly SnmpOptions _options = options.Value;

    private static readonly (string Name, string Oid)[] InterfaceCounters =
    [
        ("ifInOctets", SnmpOids.IfInOctets),
        ("ifOutOctets", SnmpOids.IfOutOctets),
        ("ifInErrors", SnmpOids.IfInErrors),
        ("ifOutErrors", SnmpOids.IfOutErrors)
    ];

    public async Task PollAsync(int deviceId, CancellationToken ct)
    {
        var device = await db.Devices.Include(d => d.Interfaces).FirstOrDefaultAsync(d => d.Id == deviceId, ct);
        if (device is null) return;

        var client = clients.GetClient(device.SnmpVersion);
        var target = device.ToTarget(_options.Port);
        var now = DateTime.UtcNow;
        var wasUp = device.IsUp;

        try
        {
            // Erişilebilirlik testi: sysUpTime
            var sys = await client.GetAsync(target, [SnmpOids.SysUpTime], ct);
            device.IsUp = true;
            device.LastSeen = now;

            if (sys.FirstOrDefault(v => v.Oid.EndsWith("1.3.6.1.2.1.1.3.0")) is { Numeric: { } ticks })
                AddMetric(device.Id, null, SnmpOids.SysUpTime, "sysUpTime", ticks.ToString("0"), ticks, now);

            await PollInterfacesAsync(client, target, device, now, ct);
            await PollRuleOidsAsync(client, target, device, now, ct);
        }
        catch (SnmpException ex)
        {
            device.IsUp = false;
            logger.LogWarning("Cihaz yanıt vermiyor: {Device} ({Message})", device.Name, ex.Message);
        }

        if (wasUp != device.IsUp)
            logger.LogInformation("Cihaz durumu değişti: {Device} {Old} → {New}", device.Name,
                wasUp ? "Up" : "Down", device.IsUp ? "Up" : "Down");

        await db.SaveChangesAsync(ct);
    }

    private async Task PollInterfacesAsync(ISnmpClient client, SnmpTarget target, Device device, DateTime now, CancellationToken ct)
    {
        if (device.Interfaces.Count == 0) return;
        var byIndex = device.Interfaces.ToDictionary(i => i.IfIndex);

        try
        {
            foreach (var bind in await client.WalkAsync(target, SnmpOids.IfOperStatus, ct))
                if (SnmpOids.LastIndex(bind.Oid) is { } idx && byIndex.TryGetValue(idx, out var iface) && bind.Numeric is { } st)
                    iface.IfOperStatus = (int)st;

            foreach (var (name, oid) in InterfaceCounters)
                foreach (var bind in await client.WalkAsync(target, oid, ct))
                    if (SnmpOids.LastIndex(bind.Oid) is { } idx && byIndex.TryGetValue(idx, out var iface) && bind.Numeric is { } v)
                        AddMetric(device.Id, iface.Id, oid, name, bind.Value, v, now);
        }
        catch (SnmpException ex)
        {
            // Arayüz verisi alınamadı ama cihaz yanıt verdi; Up durumu korunur
            logger.LogWarning("Arayüz metrikleri okunamadı: {Device} ({Message})", device.Name, ex.Message);
        }
    }

    /// <summary>Bu cihaza uygulanan metrik eşik kurallarındaki OID'leri okuyup metrik olarak kaydeder.</summary>
    private async Task PollRuleOidsAsync(ISnmpClient client, SnmpTarget target, Device device, DateTime now, CancellationToken ct)
    {
        var rules = await db.AlertRules.AsNoTracking()
            .Where(r => r.IsEnabled && r.Type == AlertRuleType.MetricThreshold && r.Oid != null
                        && (r.DeviceId == null || r.DeviceId == device.Id))
            .ToListAsync(ct);
        if (rules.Count == 0) return;

        var oids = rules.Select(r => r.Oid!).Distinct().ToList();
        try
        {
            var result = await client.GetAsync(target, oids, ct);
            foreach (var bind in result)
            {
                var oid = bind.Oid.TrimStart('.');
                var rule = rules.FirstOrDefault(r => r.Oid!.TrimStart('.') == oid);
                AddMetric(device.Id, null, oid, rule?.MetricName ?? oid, bind.Value, bind.Numeric, now);
            }
        }
        catch (SnmpException ex)
        {
            logger.LogWarning("Kural OID'leri okunamadı: {Device} ({Message})", device.Name, ex.Message);
        }
    }

    private void AddMetric(int deviceId, int? interfaceId, string oid, string name, string value, double? numeric, DateTime now) =>
        db.SnmpMetrics.Add(new SnmpMetric
        {
            DeviceId = deviceId,
            InterfaceId = interfaceId,
            Oid = oid.TrimStart('.'),
            Name = name,
            Value = value.Length > 1000 ? value[..1000] : value,
            NumericValue = numeric,
            Timestamp = now
        });
}
