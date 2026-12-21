using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

/// <summary>Alarm kurallarını değerlendirir ve (tekrarı önleyerek) Alert kayıtları üretir.</summary>
public class AlarmEvaluator(
    NetMonDbContext db,
    IOptions<AlarmOptions> options,
    ILogger<AlarmEvaluator> logger) : IAlarmEvaluator
{
    private readonly AlarmOptions _options = options.Value;

    /// <summary>Metrik değerinin bu süreden eskiyse kural değerlendirmesinde yok sayılır.</summary>
    private static readonly TimeSpan MetricFreshness = TimeSpan.FromHours(1);

    public static bool Compare(double value, ComparisonOperator op, double threshold) => op switch
    {
        ComparisonOperator.GreaterThan => value > threshold,
        ComparisonOperator.GreaterOrEqual => value >= threshold,
        ComparisonOperator.LessThan => value < threshold,
        ComparisonOperator.LessOrEqual => value <= threshold,
        ComparisonOperator.Equal => Math.Abs(value - threshold) < 1e-9,
        ComparisonOperator.NotEqual => Math.Abs(value - threshold) >= 1e-9,
        _ => false
    };

    public static string Symbol(ComparisonOperator op) => op switch
    {
        ComparisonOperator.GreaterThan => ">",
        ComparisonOperator.GreaterOrEqual => ">=",
        ComparisonOperator.LessThan => "<",
        ComparisonOperator.LessOrEqual => "<=",
        ComparisonOperator.Equal => "==",
        _ => "!="
    };

    public async Task<int> EvaluateMetricRulesAsync(CancellationToken ct)
    {
        var rules = await db.AlertRules.AsNoTracking()
            .Where(r => r.IsEnabled && r.Type == AlertRuleType.MetricThreshold
                        && r.Oid != null && r.Operator != null && r.Threshold != null)
            .ToListAsync(ct);
        if (rules.Count == 0) return 0;

        var since = DateTime.UtcNow - MetricFreshness;
        var created = 0;

        foreach (var rule in rules)
        {
            var oid = rule.Oid!.TrimStart('.');
            var query = db.SnmpMetrics.AsNoTracking()
                .Where(m => m.Oid == oid && m.NumericValue != null && m.Timestamp >= since);
            if (rule.DeviceId is { } did) query = query.Where(m => m.DeviceId == did);

            // Her (cihaz, arayüz) için en son örnek
            var rows = await query.OrderByDescending(m => m.Timestamp)
                .Select(m => new { m.DeviceId, m.InterfaceId, m.NumericValue })
                .Take(5000).ToListAsync(ct);
            var latest = rows.GroupBy(r => (r.DeviceId, r.InterfaceId)).Select(g => g.First());

            foreach (var m in latest)
            {
                if (!Compare(m.NumericValue!.Value, rule.Operator!.Value, rule.Threshold!.Value)) continue;

                var message = $"{rule.MetricName ?? oid} {Symbol(rule.Operator.Value)} {rule.Threshold} " +
                              $"(değer: {m.NumericValue:0.##})";
                if (await TryCreateAlertAsync(rule, m.DeviceId, message, rule.MinSeverity ?? 4, ct)) created++;
            }
        }

        if (created > 0) await db.SaveChangesAsync(ct);
        return created;
    }

    public async Task<(int Created, long LastId)> EvaluateSyslogRulesAsync(long afterId, CancellationToken ct)
    {
        var messages = await db.SyslogMessages.AsNoTracking()
            .Where(s => s.Id > afterId && s.DeviceId != null)
            .OrderBy(s => s.Id).Take(2000).ToListAsync(ct);

        var lastId = afterId;
        if (messages.Count == 0)
        {
            // Cihazsız mesajlar da imleci ilerletmeli
            var max = await db.SyslogMessages.MaxAsync(s => (long?)s.Id, ct);
            return (0, max is { } m && m > afterId ? m : afterId);
        }
        lastId = messages[^1].Id;

        var rules = await db.AlertRules.AsNoTracking()
            .Where(r => r.IsEnabled && r.Type == AlertRuleType.SyslogKeyword && r.Keyword != null)
            .ToListAsync(ct);

        var created = 0;
        foreach (var msg in messages)
        foreach (var rule in rules)
        {
            if (rule.DeviceId is { } rd && rd != msg.DeviceId) continue;
            if (rule.MinSeverity is { } min && msg.Severity > min) continue;
            if (!msg.Message.Contains(rule.Keyword!, StringComparison.OrdinalIgnoreCase)) continue;

            var text = msg.Message.Length > 300 ? msg.Message[..300] : msg.Message;
            if (await TryCreateAlertAsync(rule, msg.DeviceId!.Value, $"Syslog: {text}", msg.Severity, ct)) created++;
        }

        if (created > 0) await db.SaveChangesAsync(ct);
        return (created, lastId);
    }

    /// <summary>Aynı kural+cihaz için süre içinde onaylanmamış alarm varsa yenisini üretmez.</summary>
    private async Task<bool> TryCreateAlertAsync(AlertRule rule, int deviceId, string message, int severity, CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-_options.DedupMinutes);
        var exists = await db.Alerts.AnyAsync(a => a.AlertRuleId == rule.Id && a.DeviceId == deviceId
                                                   && !a.IsAcknowledged && a.CreatedAt >= cutoff, ct)
                     || db.Alerts.Local.Any(a => a.AlertRuleId == rule.Id && a.DeviceId == deviceId
                                                 && !a.IsAcknowledged && a.CreatedAt >= cutoff);
        if (exists) return false;

        db.Alerts.Add(new Alert
        {
            AlertRuleId = rule.Id,
            DeviceId = deviceId,
            Message = message.Length > 1000 ? message[..1000] : message,
            Severity = Math.Clamp(severity, 0, 7),
            CreatedAt = DateTime.UtcNow
        });
        logger.LogInformation("Alarm üretildi: kural={Rule} cihaz={DeviceId}", rule.Name, deviceId);
        return true;
    }
}
