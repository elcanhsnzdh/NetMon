namespace NetMon.Core.Entities;

/// <summary>Bir cihazdan okunan tek bir SNMP metrik örneği.</summary>
public class SnmpMetric
{
    public long Id { get; set; }
    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;

    /// <summary>Arayüze ait metriklerde dolu, cihaz geneli metriklerde boştur.</summary>
    public int? InterfaceId { get; set; }
    public DeviceInterface? Interface { get; set; }

    public string Oid { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    /// <summary>Ham değer (metin olarak).</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>Değer sayısal ise çözümlenmiş hali; eşik karşılaştırması ve grafikler için.</summary>
    public double? NumericValue { get; set; }

    /// <summary>Örnekleme zamanı (UTC).</summary>
    public DateTime Timestamp { get; set; }
}
