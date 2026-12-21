using NetMon.Core.Enums;

namespace NetMon.Core.Entities;

/// <summary>Alarm kuralı (metrik eşiği veya syslog anahtar kelimesi).</summary>
public class AlertRule
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public AlertRuleType Type { get; set; }

    /// <summary>Boşsa kural tüm cihazlara uygulanır.</summary>
    public int? DeviceId { get; set; }
    public Device? Device { get; set; }

    // --- MetricThreshold alanları ---
    public string? MetricName { get; set; }
    public string? Oid { get; set; }
    public ComparisonOperator? Operator { get; set; }
    public double? Threshold { get; set; }

    // --- SyslogKeyword alanları ---
    public string? Keyword { get; set; }

    /// <summary>Bu değer ve daha kritik (sayısal olarak daha küçük) severity'ler eşleşir (0-7).</summary>
    public int? MinSeverity { get; set; }

    public bool IsEnabled { get; set; } = true;

    /// <summary>Oluşturulma zamanı (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}
