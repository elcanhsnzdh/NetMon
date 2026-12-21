using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Api.Auth;
using NetMon.Core.Dtos;
using NetMon.Core.Interfaces;

namespace NetMon.Api.Controllers;

[ApiController]
[Route("api/v1/alerts")]
[Authorize(Roles = Roles.AdminOrViewer)]
public class AlertsController(IAlertService alerts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResultDto<AlertDto>>> List(
        [FromQuery] bool? acknowledged, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default) =>
        Ok(await alerts.ListAlertsAsync(acknowledged, page, pageSize, ct));

    /// <summary>Alarmı onaylar. Durumu değiştirdiği için yalnızca Admin.</summary>
    [HttpPost("{id:long}/acknowledge")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Acknowledge(long id, CancellationToken ct) =>
        await alerts.AcknowledgeAsync(id, User.GetUserId(), ct) ? NoContent() : NotFound();
}
