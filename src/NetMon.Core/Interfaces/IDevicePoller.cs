using NetMon.Core.Entities;

namespace NetMon.Core.Interfaces;

/// <summary>Tek bir cihazı yoklar, metrikleri kaydeder ve Up/Down durumunu günceller.</summary>
public interface IDevicePoller
{
    Task PollAsync(int deviceId, CancellationToken ct);
}
