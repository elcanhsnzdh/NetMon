namespace NetMon.Core.Options;

/// <summary>SNMP ayarları (appsettings: "Snmp").</summary>
public class SnmpOptions
{
    public const string SectionName = "Snmp";

    public int TimeoutMs { get; set; } = 3000;
    public int Retries { get; set; } = 2;
    public string DefaultCommunity { get; set; } = "public";
    public int Port { get; set; } = 161;

    /// <summary>Tek bir WALK işleminde döndürülecek en fazla kayıt sayısı.</summary>
    public int MaxWalkResults { get; set; } = 2000;

    /// <summary>SNMPv3 WALK sırasında GETBULK ile istenen tekrar sayısı.</summary>
    public int BulkMaxRepetitions { get; set; } = 10;
}
