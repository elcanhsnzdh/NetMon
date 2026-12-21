using NetMon.Core.Dtos;

namespace NetMon.Core.Interfaces;

public interface IAlertService
{
    Task<IReadOnlyList<AlertRuleDto>> ListRulesAsync(CancellationToken ct);
    Task<AlertRuleDto?> GetRuleAsync(int id, CancellationToken ct);
    Task<AlertRuleDto> CreateRuleAsync(AlertRuleSaveDto dto, int userId, CancellationToken ct);
    Task<AlertRuleDto?> UpdateRuleAsync(int id, AlertRuleSaveDto dto, int userId, CancellationToken ct);
    Task<bool> DeleteRuleAsync(int id, int userId, CancellationToken ct);

    Task<PagedResultDto<AlertDto>> ListAlertsAsync(bool? acknowledged, int page, int pageSize, CancellationToken ct);
    Task<bool> AcknowledgeAsync(long alertId, int userId, CancellationToken ct);
}
