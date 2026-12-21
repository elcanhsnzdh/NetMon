using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Api.Auth;
using NetMon.Core.Dtos;
using NetMon.Core.Interfaces;

namespace NetMon.Api.Controllers;

[ApiController]
[Route("api/v1/devices/{deviceId:int}/snmp")]
[Authorize(Roles = Roles.AdminOrViewer)]
public class SnmpController(ISnmpManagementService snmp) : ControllerBase
{
    [HttpPost("get")]
    public async Task<ActionResult<IReadOnlyList<SnmpValueDto>>> Get(int deviceId, SnmpOidRequestDto request, CancellationToken ct) =>
        await snmp.GetAsync(deviceId, request.Oid, ct) is { } r ? Ok(r) : NotFound();

    [HttpPost("walk")]
    public async Task<ActionResult<IReadOnlyList<SnmpValueDto>>> Walk(int deviceId, SnmpOidRequestDto request, CancellationToken ct) =>
        await snmp.WalkAsync(deviceId, request.Oid, ct) is { } r ? Ok(r) : NotFound();

    /// <summary>SNMP SET: yalnızca Admin.</summary>
    [HttpPost("set")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Set(int deviceId, SnmpSetRequestDto request, CancellationToken ct) =>
        await snmp.SetAsync(deviceId, request, User.GetUserId(), ct) ? NoContent() : NotFound();

    /// <summary>Arayüz keşfi (ifTable); sonuçları kaydeder. Yalnızca Admin.</summary>
    [HttpPost("discover-interfaces")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<IReadOnlyList<InterfaceDto>>> Discover(int deviceId, CancellationToken ct) =>
        await snmp.DiscoverInterfacesAsync(deviceId, User.GetUserId(), ct) is { } r ? Ok(r) : NotFound();

    /// <summary>Cihazı hemen yoklar.</summary>
    [HttpPost("poll")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Poll(int deviceId, CancellationToken ct) =>
        await snmp.PollNowAsync(deviceId, ct) ? NoContent() : NotFound();
}
