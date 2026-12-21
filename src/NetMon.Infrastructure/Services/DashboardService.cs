using Microsoft.EntityFrameworkCore;
using NetMon.Core.Dtos;
using NetMon.Core.Interfaces;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

public class DashboardService(NetMonDbContext db) : IDashboardService
{
    public async Task<DashboardDto> GetAsync(CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddHours(-24);
        var devices = await db.Devices.AsNoTracking().ToListAsync(ct);

        var bySeverity = await db.SyslogMessages.AsNoTracking().Where(s => s.Timestamp >= since)
            .GroupBy(s => s.Severity).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);

        var recentAlerts = await db.Alerts.AsNoTracking()
            .Include(a => a.AlertRule).Include(a => a.Device).Include(a => a.AcknowledgedByUser)
            .OrderByDescending(a => a.CreatedAt).Take(10).ToListAsync(ct);

        var recentSyslog = await db.SyslogMessages.AsNoTracking().Include(s => s.Device)
            .OrderByDescending(s => s.Timestamp).ThenByDescending(s => s.Id).Take(10).ToListAsync(ct);

        return new DashboardDto
        {
            TotalDevices = devices.Count,
            DevicesUp = devices.Count(d => d.IsUp),
            DevicesDown = devices.Count(d => !d.IsUp),
            ActiveAlerts = await db.Alerts.CountAsync(a => !a.IsAcknowledged, ct),
            SyslogLast24h = bySeverity.Sum(x => x.Count),
            SyslogBySeverity = bySeverity.ToDictionary(x => x.Key, x => x.Count),
            DownDevices = devices.Where(d => !d.IsUp).Select(d => d.ToDto()).ToList(),
            RecentAlerts = recentAlerts.Select(a => a.ToDto()).ToList(),
            RecentSyslog = recentSyslog.Select(s => s.ToDto()).ToList()
        };
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetAuditAsync(int take, CancellationToken ct) =>
        await db.AuditLogs.AsNoTracking().Include(a => a.User)
            .OrderByDescending(a => a.Timestamp).ThenByDescending(a => a.Id)
            .Take(Math.Clamp(take, 1, 500))
            .Select(a => new AuditLogDto
            {
                Id = a.Id, Username = a.User.Username, Action = a.Action, Target = a.Target, Timestamp = a.Timestamp
            }).ToListAsync(ct);
}
