namespace NetMon.Core.Options;

/// <summary>Syslog alıcı ayarları (appsettings: "Syslog").</summary>
public class SyslogOptions
{
    public const string SectionName = "Syslog";

    public bool Enabled { get; set; } = true;
    public int Port { get; set; } = 514;

    /// <summary>Dinlenecek adres; boşsa tüm arayüzler.</summary>
    public string ListenAddress { get; set; } = "0.0.0.0";
}
