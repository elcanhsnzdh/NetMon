namespace NetMon.Core.Options;

/// <summary>Alarm değerlendirme ayarları (appsettings: "Alarm").</summary>
public class AlarmOptions
{
    public const string SectionName = "Alarm";

    public bool Enabled { get; set; } = true;
    public int EvaluationIntervalSeconds { get; set; } = 30;

    /// <summary>Aynı kural+cihaz için onaylanmamış alarm varken bu süre içinde yenisi üretilmez (dk).</summary>
    public int DedupMinutes { get; set; } = 15;
}
