using Microsoft.EntityFrameworkCore;
using NetMon.Core.Dtos;
using NetMon.Core.Interfaces;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

public class MetricService(NetMonDbContext db) : IMetricService
{
    /// <summary>Sayaç (counter) metrikleri; grafikte artış hızı (saniye başına) olarak sunulur.</summary>
    private static readonly HashSet<string> CounterNames = ["ifInOctets", "ifOutOctets", "ifInErrors", "ifOutErrors"];

    public async Task<IReadOnlyList<MetricSeriesDto>> GetSeriesAsync(
        int deviceId, string? name, DateTime from, DateTime to, CancellationToken ct)
    {
        var query = db.SnmpMetrics.AsNoTracking()
            .Where(m => m.DeviceId == deviceId && m.Timestamp >= from && m.Timestamp <= to);
        if (!string.IsNullOrWhiteSpace(name)) query = query.Where(m => m.Name == name);

        var rows = await query.OrderBy(m => m.Timestamp)
            .Select(m => new { m.Name, m.InterfaceId, m.Timestamp, m.NumericValue })
            .Take(50_000)
            .ToListAsync(ct);

        return rows.GroupBy(r => (r.Name, r.InterfaceId)).Select(g =>
        {
            var series = new MetricSeriesDto { Name = g.Key.Name, InterfaceId = g.Key.InterfaceId };
            if (CounterNames.Contains(g.Key.Name))
                series.Points = ToRates(g.ToList().Select(r => (r.Timestamp, r.NumericValue)).ToList());
            else
                series.Points = g.Select(r => new MetricPointDto { Timestamp = r.Timestamp, Value = r.NumericValue }).ToList();
            return series;
        }).ToList();
    }

    /// <summary>Ardışık sayaç örneklerinden saniyelik artış hızı hesaplar; sayaç sıfırlanması atlanır.</summary>
    public static List<MetricPointDto> ToRates(IReadOnlyList<(DateTime Timestamp, double? Value)> samples)
    {
        var points = new List<MetricPointDto>();
        for (var i = 1; i < samples.Count; i++)
        {
            var (t0, v0) = samples[i - 1];
            var (t1, v1) = samples[i];
            var seconds = (t1 - t0).TotalSeconds;
            if (v0 is null || v1 is null || seconds <= 0 || v1 < v0) continue;
            points.Add(new MetricPointDto { Timestamp = t1, Value = (v1.Value - v0.Value) / seconds });
        }
        return points;
    }
}
