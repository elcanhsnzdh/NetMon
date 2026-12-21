using System.ComponentModel.DataAnnotations;

namespace NetMon.Core.Dtos;

/// <summary>SNMP varbind sonucu.</summary>
public class SnmpValueDto
{
    public string Oid { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public class SnmpOidRequestDto
{
    [Required] public string Oid { get; set; } = string.Empty;
}

/// <summary>SNMP SET isteği. Değer tipi: Integer, OctetString, IpAddress, ObjectIdentifier, Counter32, Gauge32, TimeTicks.</summary>
public class SnmpSetRequestDto
{
    [Required] public string Oid { get; set; } = string.Empty;
    [Required] public string Type { get; set; } = "OctetString";
    [Required] public string Value { get; set; } = string.Empty;
}

public class MetricPointDto
{
    public DateTime Timestamp { get; set; }
    public double? Value { get; set; }
}

public class MetricSeriesDto
{
    public string Name { get; set; } = string.Empty;
    public int? InterfaceId { get; set; }
    public List<MetricPointDto> Points { get; set; } = new();
}
