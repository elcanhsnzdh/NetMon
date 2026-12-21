using System.ComponentModel.DataAnnotations;
using NetMon.Core.Enums;

namespace NetMon.Core.Dtos;

public class AlertRuleDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public AlertRuleType Type { get; set; }
    public int? DeviceId { get; set; }
    public string? DeviceName { get; set; }
    public string? MetricName { get; set; }
    public string? Oid { get; set; }
    public ComparisonOperator? Operator { get; set; }
    public double? Threshold { get; set; }
    public string? Keyword { get; set; }
    public int? MinSeverity { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AlertRuleSaveDto
{
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    public AlertRuleType Type { get; set; }
    public int? DeviceId { get; set; }
    public string? MetricName { get; set; }
    public string? Oid { get; set; }
    public ComparisonOperator? Operator { get; set; }
    public double? Threshold { get; set; }
    public string? Keyword { get; set; }
    [Range(0, 7)] public int? MinSeverity { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public class AlertDto
{
    public long Id { get; set; }
    public int AlertRuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public int DeviceId { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int Severity { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsAcknowledged { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public string? AcknowledgedBy { get; set; }
}
