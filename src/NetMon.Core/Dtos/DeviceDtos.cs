using System.ComponentModel.DataAnnotations;
using NetMon.Core.Enums;

namespace NetMon.Core.Dtos;

/// <summary>Cihaz listeleme/detay çıktısı. Gizli değerler içermez.</summary>
public class DeviceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public SnmpVersion SnmpVersion { get; set; }
    public bool HasCommunity { get; set; }
    public bool HasWriteCommunity { get; set; }
    public string? SnmpV3Username { get; set; }
    public AuthProtocol? AuthProtocol { get; set; }
    public PrivProtocol? PrivProtocol { get; set; }
    public int? PollIntervalSec { get; set; }
    public bool IsUp { get; set; }
    public DateTime? LastSeen { get; set; }
}

/// <summary>Cihaz ekleme/düzenleme girdisi. Boş gizli alanlar düzenlemede mevcut değeri korur.</summary>
public class DeviceSaveDto
{
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    [Required, StringLength(255)] public string IpAddress { get; set; } = string.Empty;
    public SnmpVersion SnmpVersion { get; set; } = SnmpVersion.V2c;
    [StringLength(200)] public string? SnmpCommunity { get; set; }
    [StringLength(200)] public string? SnmpWriteCommunity { get; set; }
    public string? SnmpV3Username { get; set; }
    public AuthProtocol? AuthProtocol { get; set; }
    [StringLength(200)] public string? AuthPassword { get; set; }
    public PrivProtocol? PrivProtocol { get; set; }
    [StringLength(200)] public string? PrivPassword { get; set; }
    [Range(5, 86400)] public int? PollIntervalSec { get; set; }
}

public class InterfaceDto
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public int IfIndex { get; set; }
    public string IfDescr { get; set; } = string.Empty;
    public long IfSpeed { get; set; }
    public int IfOperStatus { get; set; }
    public int IfAdminStatus { get; set; }
}
