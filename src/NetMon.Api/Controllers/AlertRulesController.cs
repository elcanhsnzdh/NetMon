using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Api.Auth;
using NetMon.Core.Dtos;
using NetMon.Core.Interfaces;

namespace NetMon.Api.Controllers;

[ApiController]
[Route("api/v1/alert-rules")]
[Authorize(Roles = Roles.AdminOrViewer)]
public class AlertRulesController(IAlertService alerts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AlertRuleDto>>> List(CancellationToken ct) =>
        Ok(await alerts.ListRulesAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AlertRuleDto>> Get(int id, CancellationToken ct) =>
        await alerts.GetRuleAsync(id, ct) is { } r ? Ok(r) : NotFound();

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<AlertRuleDto>> Create(AlertRuleSaveDto dto, CancellationToken ct)
    {
        var created = await alerts.CreateRuleAsync(dto, User.GetUserId(), ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<AlertRuleDto>> Update(int id, AlertRuleSaveDto dto, CancellationToken ct) =>
        await alerts.UpdateRuleAsync(id, dto, User.GetUserId(), ct) is { } r ? Ok(r) : NotFound();

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await alerts.DeleteRuleAsync(id, User.GetUserId(), ct) ? NoContent() : NotFound();
}
