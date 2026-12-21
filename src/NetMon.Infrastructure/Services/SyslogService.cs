using Microsoft.EntityFrameworkCore;
using NetMon.Core.Dtos;
using NetMon.Core.Entities;
using NetMon.Core.Interfaces;
using NetMon.Infrastructure.Data;
using NetMon.Infrastructure.Syslog;

namespace NetMon.Infrastructure.Services;

public class SyslogService(NetMonDbContext db) : ISyslogService
{
    public async Task<PagedResultDto<SyslogMessageDto>> QueryAsync(SyslogQueryDto q, CancellationToken ct)
    {
        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, 500);

        var query = db.SyslogMessages.AsNoTracking().AsQueryable();
        if (q.DeviceId is { } did) query = query.Where(s => s.DeviceId == did);
        if (q.MaxSeverity is { } sev) query = query.Where(s => s.Severity <= sev);
        if (q.From is { } from) query = query.Where(s => s.Timestamp >= from);
        if (q.To is { } to) query = query.Where(s => s.Timestamp <= to);
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var pattern = $"%{q.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(s => EF.Functions.ILike(s.Message, pattern) || EF.Functions.ILike(s.Host, pattern));
        }

        var total = await query.CountAsync(ct);
        var items = await query.Include(s => s.Device)
            .OrderByDescending(s => s.Timestamp).ThenByDescending(s => s.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);

        return new PagedResultDto<SyslogMessageDto>
        {
            Items = items.Select(s => s.ToDto()).ToList(),
            Page = page,
            PageSize = size,
            TotalCount = total
        };
    }

    public async Task IngestAsync(string sourceIp, string rawMessage, CancellationToken ct)
    {
        var parsed = SyslogParser.Parse(rawMessage);
        var deviceId = await db.Devices.Where(d => d.IpAddress == sourceIp)
            .Select(d => (int?)d.Id).FirstOrDefaultAsync(ct);

        db.SyslogMessages.Add(new SyslogMessage
        {
            Host = Truncate(parsed.Hostname ?? sourceIp, 255),
            DeviceId = deviceId,
            Facility = parsed.Facility,
            Severity = parsed.Severity,
            Timestamp = DateTime.UtcNow,
            Message = Truncate(parsed.Message, 4000),
            RawMessage = Truncate(rawMessage, 8000)
        });
        await db.SaveChangesAsync(ct);
    }

    private static string Truncate(string s, int max) => s.Length > max ? s[..max] : s;
}
