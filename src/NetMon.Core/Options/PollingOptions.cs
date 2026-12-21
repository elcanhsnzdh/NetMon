namespace NetMon.Core.Options;

/// <summary>SNMP polling ayarları (appsettings: "Polling").</summary>
public class PollingOptions
{
    public const string SectionName = "Polling";

    public bool Enabled { get; set; } = true;

    /// <summary>Genel polling aralığı (sn). Cihaza özel değer varsa o kullanılır.</summary>
    public int IntervalSeconds { get; set; } = 60;

    /// <summary>Aynı anda yoklanacak en fazla cihaz sayısı.</summary>
    public int MaxParallelism { get; set; } = 8;
}
