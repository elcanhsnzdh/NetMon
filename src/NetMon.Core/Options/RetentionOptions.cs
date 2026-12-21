namespace NetMon.Core.Options;

/// <summary>Eski veri temizliği ayarları (appsettings: "Retention").</summary>
public class RetentionOptions
{
    public const string SectionName = "Retention";

    /// <summary>Genel saklama süresi (gün); alt değerler boşsa bu kullanılır.</summary>
    public int Days { get; set; } = 30;

    public int? MetricDays { get; set; }
    public int? SyslogDays { get; set; }
    public int? AlertDays { get; set; }
    public int? AuditDays { get; set; }

    /// <summary>Temizlik görevinin çalışma aralığı (saat).</summary>
    public int RunIntervalHours { get; set; } = 6;
}
