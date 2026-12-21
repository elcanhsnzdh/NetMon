using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Options;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.BackgroundServices;

/// <summary>Saklama süresini aşan metrik, syslog, onaylı alarm ve denetim kayıtlarını siler.</summary>
public class DataRetentionService(
    IServiceScopeFactory scopeFactory,
    IOptions<RetentionOptions> options,
    ILogger<DataRetentionService> logger) : BackgroundService
{
    private readonly RetentionOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromHours(Math.Max(1, _options.RunIntervalHours));
        try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); } catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                await CleanAsync(scope.ServiceProvider.GetRequiredService<NetMonDbContext>(), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Veri temizliği sırasında hata oluştu.");
            }

            try { await Task.Delay(interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    /// <summary>Tek seferlik temizlik; silinen toplam kayıt sayısını döner.</summary>
    public async Task<int> CleanAsync(NetMonDbContext db, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        DateTime Cutoff(int? days) => now.AddDays(-Math.Max(1, days ?? _options.Days));

        var metricCut = Cutoff(_options.MetricDays);
        var syslogCut = Cutoff(_options.SyslogDays);
        var alertCut = Cutoff(_options.AlertDays);
        var auditCut = Cutoff(_options.AuditDays);

        var metrics = await db.SnmpMetrics.Where(m => m.Timestamp < metricCut).ExecuteDeleteAsync(ct);
        var syslog = await db.SyslogMessages.Where(s => s.Timestamp < syslogCut).ExecuteDeleteAsync(ct);
        var alerts = await db.Alerts.Where(a => a.IsAcknowledged && a.CreatedAt < alertCut).ExecuteDeleteAsync(ct);
        var audit = await db.AuditLogs.Where(a => a.Timestamp < auditCut).ExecuteDeleteAsync(ct);

        logger.LogInformation("Veri temizliği tamamlandı: metrik={Metrics} syslog={Syslog} alarm={Alerts} denetim={Audit}",
            metrics, syslog, alerts, audit);
        return metrics + syslog + alerts + audit;
    }
}
