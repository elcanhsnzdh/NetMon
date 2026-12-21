namespace NetMon.Infrastructure.Services;

/// <summary>Kullanılan standart MIB-II OID'leri.</summary>
internal static class SnmpOids
{
    public const string SysDescr = "1.3.6.1.2.1.1.1.0";
    public const string SysUpTime = "1.3.6.1.2.1.1.3.0";
    public const string SysName = "1.3.6.1.2.1.1.5.0";

    public const string IfDescr = "1.3.6.1.2.1.2.2.1.2";
    public const string IfSpeed = "1.3.6.1.2.1.2.2.1.5";
    public const string IfAdminStatus = "1.3.6.1.2.1.2.2.1.7";
    public const string IfOperStatus = "1.3.6.1.2.1.2.2.1.8";
    public const string IfInOctets = "1.3.6.1.2.1.2.2.1.10";
    public const string IfInErrors = "1.3.6.1.2.1.2.2.1.14";
    public const string IfOutOctets = "1.3.6.1.2.1.2.2.1.16";
    public const string IfOutErrors = "1.3.6.1.2.1.2.2.1.20";

    /// <summary>OID'nin son bileşenini (ifIndex) döner; çözümlenemezse null.</summary>
    public static int? LastIndex(string oid)
    {
        var i = oid.LastIndexOf('.');
        return i >= 0 && int.TryParse(oid[(i + 1)..], out var n) ? n : null;
    }
}
