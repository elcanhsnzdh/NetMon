using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Dtos;
using NetMon.Core.Entities;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

public class SnmpManagementService(
    NetMonDbContext db,
    ISnmpClientFactory clients,
    IDevicePoller poller,
    IOptions<SnmpOptions> options,
    ILogger<SnmpManagementService> logger) : ISnmpManagementService
{
    private readonly SnmpOptions _options = options.Value;

    public async Task<IReadOnlyList<SnmpValueDto>?> GetAsync(int deviceId, string oid, CancellationToken ct)
    {
        var device = await db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == deviceId, ct);
        if (device is null) return null;

        var result = await clients.GetClient(device.SnmpVersion)
            .GetAsync(device.ToTarget(_options.Port), [oid], ct);
        return result.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<SnmpValueDto>?> WalkAsync(int deviceId, string oid, CancellationToken ct)
    {
        var device = await db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == deviceId, ct);
        if (device is null) return null;

        var result = await clients.GetClient(device.SnmpVersion)
            .WalkAsync(device.ToTarget(_options.Port), oid, ct);
        return result.Select(ToDto).ToList();
    }

    public async Task<bool> SetAsync(int deviceId, SnmpSetRequestDto request, int userId, CancellationToken ct)
    {
        var device = await db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == deviceId, ct);
        if (device is null) return false;

        // Denetim kaydı: değer gizli olabileceği için yalnızca OID ve tip yazılır
        logger.LogInformation("SNMP SET: cihaz={Device} oid={Oid} tip={Type} kullanıcı={UserId}",
            device.Name, request.Oid, request.Type, userId);

        await clients.GetClient(device.SnmpVersion).SetAsync(
            device.ToTarget(_options.Port, forWrite: true),
            [new SnmpSetValue(request.Oid, request.Type, request.Value)], ct);

        db.Audit(userId, "SnmpSet", $"{device.Name}: {request.Oid} ({request.Type})");
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<InterfaceDto>?> DiscoverInterfacesAsync(int deviceId, int userId, CancellationToken ct)
    {
        var device = await db.Devices.Include(d => d.Interfaces).FirstOrDefaultAsync(d => d.Id == deviceId, ct);
        if (device is null) return null;

        var client = clients.GetClient(device.SnmpVersion);
        var target = device.ToTarget(_options.Port);

        var descr = await client.WalkAsync(target, SnmpOids.IfDescr, ct);
        var speed = ToMap(await client.WalkAsync(target, SnmpOids.IfSpeed, ct));
        var admin = ToMap(await client.WalkAsync(target, SnmpOids.IfAdminStatus, ct));
        var oper = ToMap(await client.WalkAsync(target, SnmpOids.IfOperStatus, ct));

        foreach (var d in descr)
        {
            if (SnmpOids.LastIndex(d.Oid) is not { } index) continue;
            var iface = device.Interfaces.FirstOrDefault(i => i.IfIndex == index);
            if (iface is null)
            {
                iface = new DeviceInterface { DeviceId = device.Id, IfIndex = index };
                device.Interfaces.Add(iface);
            }
            iface.IfDescr = d.Value.Length > 255 ? d.Value[..255] : d.Value;
            iface.IfSpeed = (long)(speed.GetValueOrDefault(index) ?? 0);
            iface.IfAdminStatus = (int)(admin.GetValueOrDefault(index) ?? 0);
            iface.IfOperStatus = (int)(oper.GetValueOrDefault(index) ?? 0);
        }

        db.Audit(userId, "InterfaceDiscovery", device.Name);
        await db.SaveChangesAsync(ct);
        return device.Interfaces.OrderBy(i => i.IfIndex).Select(i => i.ToDto()).ToList();
    }

    public async Task<bool> PollNowAsync(int deviceId, CancellationToken ct)
    {
        if (!await db.Devices.AnyAsync(d => d.Id == deviceId, ct)) return false;
        await poller.PollAsync(deviceId, ct);
        return true;
    }

    private static Dictionary<int, double?> ToMap(IEnumerable<SnmpVarBind> binds)
    {
        var map = new Dictionary<int, double?>();
        foreach (var b in binds)
            if (SnmpOids.LastIndex(b.Oid) is { } i) map[i] = b.Numeric;
        return map;
    }

    private static SnmpValueDto ToDto(SnmpVarBind v) => new() { Oid = v.Oid, Type = v.Type, Value = v.Value };
}
