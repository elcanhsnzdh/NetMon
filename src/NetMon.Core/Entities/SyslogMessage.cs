namespace NetMon.Core.Entities;

/// <summary>Alınan Syslog mesajı.</summary>
public class SyslogMessage
{
    public long Id { get; set; }

    /// <summary>Mesajı gönderen host/IP.</summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>Host IP'si bir cihazla eşleşirse dolar.</summary>
    public int? DeviceId { get; set; }
    public Device? Device { get; set; }

    /// <summary>Syslog facility (0-23).</summary>
    public int Facility { get; set; }

    /// <summary>Syslog severity (0-7).</summary>
    public int Severity { get; set; }

    /// <summary>Mesaj zamanı (UTC).</summary>
    public DateTime Timestamp { get; set; }

    public string Message { get; set; } = string.Empty;
    public string RawMessage { get; set; } = string.Empty;
}
