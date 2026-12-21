using NetMon.Core.Enums;

namespace NetMon.Core.Interfaces;

/// <summary>SNMP hedefi: cihaza bağlanmak için gereken tüm kimlik/sürüm bilgisi. v3 alanları şimdiden mevcuttur.</summary>
public sealed record SnmpTarget(
    string Address,
    int Port,
    SnmpVersion Version,
    string? Community,
    string? V3Username = null,
    AuthProtocol? AuthProtocol = null,
    string? AuthPassword = null,
    PrivProtocol? PrivProtocol = null,
    string? PrivPassword = null)
{
    // Gizli değerlerin yanlışlıkla loglanmasını önlemek için ToString yalnızca adresi içerir.
    public override string ToString() => $"{Address}:{Port} ({Version})";
}

/// <summary>SNMP'nin ham sonuç değeri.</summary>
public sealed record SnmpVarBind(string Oid, string Type, string Value)
{
    /// <summary>Değer sayısal ise çözümlenmiş hali.</summary>
    public double? Numeric =>
        double.TryParse(Value, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
}

/// <summary>SNMP SET için tipli değer.</summary>
public sealed record SnmpSetValue(string Oid, string Type, string Value);

/// <summary>SNMP erişim soyutlaması. v1/v2c uygulaması mevcut, v3 yeni uygulama olarak eklenecek.</summary>
public interface ISnmpClient
{
    /// <summary>Bu istemcinin desteklediği SNMP sürümü.</summary>
    bool Supports(SnmpVersion version);

    Task<IReadOnlyList<SnmpVarBind>> GetAsync(SnmpTarget target, IEnumerable<string> oids, CancellationToken ct);

    Task<IReadOnlyList<SnmpVarBind>> WalkAsync(SnmpTarget target, string rootOid, CancellationToken ct);

    Task SetAsync(SnmpTarget target, IEnumerable<SnmpSetValue> values, CancellationToken ct);
}

/// <summary>Cihazın SNMP sürümüne uygun ISnmpClient'i seçer.</summary>
public interface ISnmpClientFactory
{
    ISnmpClient GetClient(SnmpVersion version);
}
