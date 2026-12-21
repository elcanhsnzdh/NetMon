namespace NetMon.Core.Enums;

/// <summary>Alarm kuralı türü.</summary>
public enum AlertRuleType
{
    /// <summary>SNMP metriği eşik değeri aşıldığında tetiklenir.</summary>
    MetricThreshold,

    /// <summary>Syslog mesajında anahtar kelime geçtiğinde tetiklenir.</summary>
    SyslogKeyword
}
