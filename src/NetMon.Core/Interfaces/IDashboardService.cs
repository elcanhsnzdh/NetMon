using NetMon.Core.Dtos;

namespace NetMon.Core.Interfaces;

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(CancellationToken ct);
    Task<IReadOnlyList<AuditLogDto>> GetAuditAsync(int take, CancellationToken ct);
}
