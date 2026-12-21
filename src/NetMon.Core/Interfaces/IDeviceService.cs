using NetMon.Core.Dtos;

namespace NetMon.Core.Interfaces;

public interface IDeviceService
{
    Task<IReadOnlyList<DeviceDto>> ListAsync(CancellationToken ct);
    Task<DeviceDto?> GetAsync(int id, CancellationToken ct);
    Task<DeviceDto> CreateAsync(DeviceSaveDto dto, int userId, CancellationToken ct);
    Task<DeviceDto?> UpdateAsync(int id, DeviceSaveDto dto, int userId, CancellationToken ct);
    Task<bool> DeleteAsync(int id, int userId, CancellationToken ct);
    Task<IReadOnlyList<InterfaceDto>> ListInterfacesAsync(int deviceId, CancellationToken ct);
}
