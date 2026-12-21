using NetMon.Core.Enums;

namespace NetMon.Core.Entities;

/// <summary>İzlenen ağ cihazı. API'den doğrudan dönmez, DTO kullanılmalıdır.</summary>
public class Device
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public SnmpVersion SnmpVersion { get; set; } = SnmpVersion.V2c;

    // Gizli değer: loglanmaz, DTO'suz dışarı verilmez; ileride veritabanında şifrelenebilir.
    public string? SnmpCommunity { get; set; }

    // Gizli değer: SNMP SET için kullanılır; loglanmaz, ileride şifrelenebilir.
    public string? SnmpWriteCommunity { get; set; }

    // --- SNMPv3 alanları (yalnızca V3 cihazlarda dolu) ---
    public string? SnmpV3Username { get; set; }
    public AuthProtocol? AuthProtocol { get; set; }

    // Gizli değer: loglanmaz, ileride şifrelenebilir.
    public string? AuthPassword { get; set; }
    public PrivProtocol? PrivProtocol { get; set; }

    // Gizli değer: loglanmaz, ileride şifrelenebilir.
    public string? PrivPassword { get; set; }

    /// <summary>Cihaza özel polling aralığı (sn). Boşsa genel Polling:IntervalSeconds kullanılır.</summary>
    public int? PollIntervalSec { get; set; }

    public bool IsUp { get; set; }

    /// <summary>Cihazdan son başarılı yanıtın zamanı (UTC).</summary>
    public DateTime? LastSeen { get; set; }

    public ICollection<DeviceInterface> Interfaces { get; set; } = new List<DeviceInterface>();
    public ICollection<SnmpMetric> Metrics { get; set; } = new List<SnmpMetric>();
}
