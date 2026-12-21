using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Api.Auth;
using NetMon.Core.Dtos;
using NetMon.Core.Interfaces;

namespace NetMon.Api.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
[Authorize(Roles = Roles.AdminOrViewer)]
public class DashboardController(IDashboardService dashboard) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken ct) => Ok(await dashboard.GetAsync(ct));

    /// <summary>Yönetim işlemleri denetim kaydı. Yalnızca Admin.</summary>
    [HttpGet("audit")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> Audit([FromQuery] int take = 100, CancellationToken ct = default) =>
        Ok(await dashboard.GetAuditAsync(take, ct));
}
