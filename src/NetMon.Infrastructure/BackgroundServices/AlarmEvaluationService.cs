using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.BackgroundServices;

/// <summary>Alarm kurallarını periyodik olarak değerlendirir.</summary>
public class AlarmEvaluationService(
    IServiceScopeFactory scopeFactory,
    IOptions<AlarmOptions> options,
    ILogger<AlarmEvaluationService> logger) : BackgroundService
{
    private readonly AlarmOptions _options = options.Value;
    private long? _lastSyslogId;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Alarm değerlendirme devre dışı.");
            return;
        }

        var interval = TimeSpan.FromSeconds(Math.Max(5, _options.EvaluationIntervalSeconds));
        try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); } catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var evaluator = scope.ServiceProvider.GetRequiredService<IAlarmEvaluator>();

                if (_lastSyslogId is null)
                {
                    // Başlangıçta eski syslog kayıtları için geriye dönük alarm üretilmez
                    var db = scope.ServiceProvider.GetRequiredService<NetMonDbContext>();
                    _lastSyslogId = await db.SyslogMessages.MaxAsync(s => (long?)s.Id, stoppingToken) ?? 0;
                }

                await evaluator.EvaluateMetricRulesAsync(stoppingToken);
                var (_, lastId) = await evaluator.EvaluateSyslogRulesAsync(_lastSyslogId.Value, stoppingToken);
                _lastSyslogId = lastId;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Alarm değerlendirmesinde hata oluştu.");
            }

            try { await Task.Delay(interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
