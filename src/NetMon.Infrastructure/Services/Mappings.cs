using NetMon.Core.Dtos;
using NetMon.Core.Entities;
using NetMon.Core.Interfaces;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

/// <summary>Entity → DTO dönüşümleri ve ortak yardımcılar. Gizli alanlar DTO'ya taşınmaz.</summary>
internal static class Mappings
{
    public static DeviceDto ToDto(this Device d) => new()
    {
        Id = d.Id,
        Name = d.Name,
        IpAddress = d.IpAddress,
        SnmpVersion = d.SnmpVersion,
        HasCommunity = !string.IsNullOrEmpty(d.SnmpCommunity),
        HasWriteCommunity = !string.IsNullOrEmpty(d.SnmpWriteCommunity),
        SnmpV3Username = d.SnmpV3Username,
        AuthProtocol = d.AuthProtocol,
        PrivProtocol = d.PrivProtocol,
        PollIntervalSec = d.PollIntervalSec,
        IsUp = d.IsUp,
        LastSeen = d.LastSeen
    };

    public static InterfaceDto ToDto(this DeviceInterface i) => new()
    {
        Id = i.Id,
        DeviceId = i.DeviceId,
        IfIndex = i.IfIndex,
        IfDescr = i.IfDescr,
        IfSpeed = i.IfSpeed,
        IfOperStatus = i.IfOperStatus,
        IfAdminStatus = i.IfAdminStatus
    };

    public static AlertRuleDto ToDto(this AlertRule r) => new()
    {
        Id = r.Id,
        Name = r.Name,
        Type = r.Type,
        DeviceId = r.DeviceId,
        DeviceName = r.Device?.Name,
        MetricName = r.MetricName,
        Oid = r.Oid,
        Operator = r.Operator,
        Threshold = r.Threshold,
        Keyword = r.Keyword,
        MinSeverity = r.MinSeverity,
        IsEnabled = r.IsEnabled,
        CreatedAt = r.CreatedAt
    };

    public static AlertDto ToDto(this Alert a) => new()
    {
        Id = a.Id,
        AlertRuleId = a.AlertRuleId,
        RuleName = a.AlertRule?.Name ?? string.Empty,
        DeviceId = a.DeviceId,
        DeviceName = a.Device?.Name ?? string.Empty,
        Message = a.Message,
        Severity = a.Severity,
        CreatedAt = a.CreatedAt,
        IsAcknowledged = a.IsAcknowledged,
        AcknowledgedAt = a.AcknowledgedAt,
        AcknowledgedBy = a.AcknowledgedByUser?.Username
    };

    public static SyslogMessageDto ToDto(this SyslogMessage s) => new()
    {
        Id = s.Id,
        Host = s.Host,
        DeviceId = s.DeviceId,
        DeviceName = s.Device?.Name,
        Facility = s.Facility,
        Severity = s.Severity,
        Timestamp = s.Timestamp,
        Message = s.Message
    };

    /// <summary>Cihazdan SNMP hedefi üretir; yazma için write community kullanılır.</summary>
    public static SnmpTarget ToTarget(this Device d, int port, bool forWrite = false) => new(
        d.IpAddress, port, d.SnmpVersion,
        forWrite ? (d.SnmpWriteCommunity ?? d.SnmpCommunity) : d.SnmpCommunity,
        d.SnmpV3Username, d.AuthProtocol, d.AuthPassword, d.PrivProtocol, d.PrivPassword);

    /// <summary>Denetim kaydı ekler (SaveChanges çağıran tarafta yapılır).</summary>
    public static void Audit(this NetMonDbContext db, int userId, string action, string target) =>
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            Target = target.Length > 255 ? target[..255] : target,
            Timestamp = DateTime.UtcNow
        });
}
