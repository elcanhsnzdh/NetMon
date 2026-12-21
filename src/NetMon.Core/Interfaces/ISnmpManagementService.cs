using NetMon.Core.Dtos;

namespace NetMon.Core.Interfaces;

/// <summary>Cihaz üzerinde etkileşimli SNMP işlemleri (GET/WALK/SET), arayüz keşfi ve anlık poll.</summary>
public interface ISnmpManagementService
{
    Task<IReadOnlyList<SnmpValueDto>?> GetAsync(int deviceId, string oid, CancellationToken ct);
    Task<IReadOnlyList<SnmpValueDto>?> WalkAsync(int deviceId, string oid, CancellationToken ct);
    Task<bool> SetAsync(int deviceId, SnmpSetRequestDto request, int userId, CancellationToken ct);

    /// <summary>ifTable'ı yürüyüp arayüzleri kaydeder; cihaz yoksa null.</summary>
    Task<IReadOnlyList<InterfaceDto>?> DiscoverInterfacesAsync(int deviceId, int userId, CancellationToken ct);

    /// <summary>Cihazı hemen yoklar; cihaz yoksa false.</summary>
    Task<bool> PollNowAsync(int deviceId, CancellationToken ct);
}
