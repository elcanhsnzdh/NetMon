namespace NetMon.Core.Entities;

/// <summary>Cihazın keşfedilen ağ arayüzü.</summary>
public class DeviceInterface
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;

    public int IfIndex { get; set; }
    public string IfDescr { get; set; } = string.Empty;

    /// <summary>Arayüz hızı (bps).</summary>
    public long IfSpeed { get; set; }

    /// <summary>SNMP ifOperStatus değeri (1=up, 2=down, ...).</summary>
    public int IfOperStatus { get; set; }

    /// <summary>SNMP ifAdminStatus değeri (1=up, 2=down, ...).</summary>
    public int IfAdminStatus { get; set; }
}
