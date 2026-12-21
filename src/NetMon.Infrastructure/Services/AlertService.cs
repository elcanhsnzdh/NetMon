using Microsoft.EntityFrameworkCore;
using NetMon.Core.Dtos;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Core.Exceptions;
using NetMon.Core.Interfaces;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

public class AlertService(NetMonDbContext db) : IAlertService
{
    public async Task<IReadOnlyList<AlertRuleDto>> ListRulesAsync(CancellationToken ct) =>
        (await db.AlertRules.AsNoTracking().Include(r => r.Device).OrderBy(r => r.Name).ToListAsync(ct))
        .Select(r => r.ToDto()).ToList();

    public async Task<AlertRuleDto?> GetRuleAsync(int id, CancellationToken ct) =>
        (await db.AlertRules.AsNoTracking().Include(r => r.Device).FirstOrDefaultAsync(r => r.Id == id, ct))?.ToDto();

    public async Task<AlertRuleDto> CreateRuleAsync(AlertRuleSaveDto dto, int userId, CancellationToken ct)
    {
        Validate(dto);
        await EnsureDeviceAsync(dto.DeviceId, ct);
        var rule = new AlertRule { CreatedAt = DateTime.UtcNow };
        Apply(rule, dto);
        db.AlertRules.Add(rule);
        db.Audit(userId, "AlertRuleCreate", rule.Name);
        await db.SaveChangesAsync(ct);
        return (await GetRuleAsync(rule.Id, ct))!;
    }

    public async Task<AlertRuleDto?> UpdateRuleAsync(int id, AlertRuleSaveDto dto, int userId, CancellationToken ct)
    {
        Validate(dto);
        var rule = await db.AlertRules.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule is null) return null;
        await EnsureDeviceAsync(dto.DeviceId, ct);
        Apply(rule, dto);
        db.Audit(userId, "AlertRuleUpdate", rule.Name);
        await db.SaveChangesAsync(ct);
        return await GetRuleAsync(id, ct);
    }

    public async Task<bool> DeleteRuleAsync(int id, int userId, CancellationToken ct)
    {
        var rule = await db.AlertRules.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule is null) return false;
        db.AlertRules.Remove(rule);
        db.Audit(userId, "AlertRuleDelete", rule.Name);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<PagedResultDto<AlertDto>> ListAlertsAsync(bool? acknowledged, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = db.Alerts.AsNoTracking().AsQueryable();
        if (acknowledged is { } ack) query = query.Where(a => a.IsAcknowledged == ack);

        var total = await query.CountAsync(ct);
        var items = await query.Include(a => a.AlertRule).Include(a => a.Device).Include(a => a.AcknowledgedByUser)
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return new PagedResultDto<AlertDto>
        {
            Items = items.Select(a => a.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<bool> AcknowledgeAsync(long alertId, int userId, CancellationToken ct)
    {
        var alert = await db.Alerts.FirstOrDefaultAsync(a => a.Id == alertId, ct);
        if (alert is null) return false;
        if (!alert.IsAcknowledged)
        {
            alert.IsAcknowledged = true;
            alert.AcknowledgedAt = DateTime.UtcNow;
            alert.AcknowledgedByUserId = userId;
            db.Audit(userId, "AlertAcknowledge", $"#{alertId}");
            await db.SaveChangesAsync(ct);
        }
        return true;
    }

    private async Task EnsureDeviceAsync(int? deviceId, CancellationToken ct)
    {
        if (deviceId is { } id && !await db.Devices.AnyAsync(d => d.Id == id, ct))
            throw new InvalidRequestException("Seçilen cihaz bulunamadı.");
    }

    private static void Validate(AlertRuleSaveDto dto)
    {
        if (dto.Type == AlertRuleType.MetricThreshold)
        {
            if (string.IsNullOrWhiteSpace(dto.Oid)) throw new InvalidRequestException("Metrik kuralı için OID zorunludur.");
            if (dto.Operator is null || dto.Threshold is null)
                throw new InvalidRequestException("Metrik kuralı için operatör ve eşik değeri zorunludur.");
        }
        else if (string.IsNullOrWhiteSpace(dto.Keyword))
        {
            throw new InvalidRequestException("Syslog kuralı için anahtar kelime zorunludur.");
        }
    }

    private static void Apply(AlertRule r, AlertRuleSaveDto dto)
    {
        r.Name = dto.Name.Trim();
        r.Type = dto.Type;
        r.DeviceId = dto.DeviceId;
        r.IsEnabled = dto.IsEnabled;
        r.MinSeverity = dto.MinSeverity;
        if (dto.Type == AlertRuleType.MetricThreshold)
        {
            r.Oid = dto.Oid!.Trim().TrimStart('.');
            r.MetricName = string.IsNullOrWhiteSpace(dto.MetricName) ? r.Oid : dto.MetricName.Trim();
            r.Operator = dto.Operator;
            r.Threshold = dto.Threshold;
            r.Keyword = null;
        }
        else
        {
            r.Keyword = dto.Keyword!.Trim();
            r.Oid = null; r.MetricName = null; r.Operator = null; r.Threshold = null;
        }
    }
}
