using NetMon.Core.Dtos;

namespace NetMon.Core.Interfaces;

public interface IMetricService
{
    /// <summary>Cihazın metrik serilerini döner (grafik için). name boşsa tüm metrikler.</summary>
    Task<IReadOnlyList<MetricSeriesDto>> GetSeriesAsync(int deviceId, string? name, DateTime from, DateTime to, CancellationToken ct);
}
