namespace NetMon.Web.Services;

/// <summary>Arayüz için ortak biçimlendirme yardımcıları.</summary>
public static class UiHelpers
{
    private static readonly string[] SeverityNames =
        ["Acil", "Alarm", "Kritik", "Hata", "Uyarı", "Bildirim", "Bilgi", "Hata ayıklama"];

    private static readonly string[] SeverityClasses =
        ["danger", "danger", "danger", "danger", "warning", "info", "secondary", "secondary"];

    public static string SeverityName(int s) => s is >= 0 and <= 7 ? SeverityNames[s] : s.ToString();
    public static string SeverityClass(int s) => s is >= 0 and <= 7 ? SeverityClasses[s] : "secondary";

    public static string Local(DateTime? utc) =>
        utc is null ? "-" : DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");

    public static string IfStatus(int s) => s switch { 1 => "Açık", 2 => "Kapalı", 3 => "Test", 5 => "Uyuyor", 7 => "Bağlantı yok", _ => "Bilinmiyor" };

    public static string Speed(long bps) => bps switch
    {
        >= 1_000_000_000 => $"{bps / 1_000_000_000.0:0.##} Gbps",
        >= 1_000_000 => $"{bps / 1_000_000.0:0.##} Mbps",
        >= 1_000 => $"{bps / 1_000.0:0.##} Kbps",
        _ => $"{bps} bps"
    };
}
