namespace NetMon.Core.Entities;

/// <summary>Bir alarm kuralı tetiklendiğinde oluşan alarm kaydı.</summary>
public class Alert
{
    public long Id { get; set; }

    public int AlertRuleId { get; set; }
    public AlertRule AlertRule { get; set; } = null!;

    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;

    public string Message { get; set; } = string.Empty;
    public int Severity { get; set; }

    /// <summary>Oluşturulma zamanı (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    public bool IsAcknowledged { get; set; }

    /// <summary>Onaylanma zamanı (UTC).</summary>
    public DateTime? AcknowledgedAt { get; set; }

    public int? AcknowledgedByUserId { get; set; }
    public User? AcknowledgedByUser { get; set; }
}
