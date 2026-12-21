using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.BackgroundServices;

/// <summary>Cihazları kendi (veya genel) polling aralığına göre periyodik olarak yoklar.</summary>
public class SnmpPollingService(
    IServiceScopeFactory scopeFactory,
    IOptions<PollingOptions> options,
    ILogger<SnmpPollingService> logger) : BackgroundService
{
    private readonly PollingOptions _options = options.Value;
    private readonly Dictionary<int, DateTime> _lastPolled = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("SNMP polling devre dışı.");
            return;
        }

        // Başlangıçta veritabanı hazır olana kadar kısa bekleme
        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken).ConfigureAwait(false);
        var tick = TimeSpan.FromSeconds(Math.Clamp(_options.IntervalSeconds, 1, 5));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollDueDevicesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Polling döngüsünde hata oluştu.");
            }

            try { await Task.Delay(tick, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task PollDueDevicesAsync(CancellationToken ct)
    {
        List<(int Id, int Interval)> devices;
        using (var scope = scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<NetMonDbContext>();
            devices = (await db.Devices.AsNoTracking().Select(d => new { d.Id, d.PollIntervalSec }).ToListAsync(ct))
                .Select(d => (d.Id, d.PollIntervalSec ?? _options.IntervalSeconds)).ToList();
        }

        var now = DateTime.UtcNow;
        var due = devices.Where(d => !_lastPolled.TryGetValue(d.Id, out var last)
                                     || (now - last).TotalSeconds >= d.Interval).Select(d => d.Id).ToList();
        foreach (var id in _lastPolled.Keys.Except(devices.Select(d => d.Id)).ToList()) _lastPolled.Remove(id);
        if (due.Count == 0) return;

        foreach (var id in due) _lastPolled[id] = now;

        await Parallel.ForEachAsync(due,
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, _options.MaxParallelism), CancellationToken = ct },
            async (id, token) =>
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<IDevicePoller>().PollAsync(id, token);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Cihaz yoklanırken beklenmeyen hata (Id={DeviceId})", id);
                }
            });
    }
}
