namespace NetMon.Core.Entities;

/// <summary>Yönetim işlemlerinin denetim kaydı.</summary>
public class AuditLog
{
    public long Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public string Action { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;

    /// <summary>İşlem zamanı (UTC).</summary>
    public DateTime Timestamp { get; set; }
}
