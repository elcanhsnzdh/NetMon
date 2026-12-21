using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Api.Auth;
using NetMon.Core.Dtos;
using NetMon.Core.Interfaces;

namespace NetMon.Api.Controllers;

[ApiController]
[Route("api/v1/devices")]
[Authorize(Roles = Roles.AdminOrViewer)]
public class DevicesController(IDeviceService devices, IMetricService metrics) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DeviceDto>>> List(CancellationToken ct) =>
        Ok(await devices.ListAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceDto>> Get(int id, CancellationToken ct) =>
        await devices.GetAsync(id, ct) is { } d ? Ok(d) : NotFound();

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<DeviceDto>> Create(DeviceSaveDto dto, CancellationToken ct)
    {
        var created = await devices.CreateAsync(dto, User.GetUserId(), ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<DeviceDto>> Update(int id, DeviceSaveDto dto, CancellationToken ct) =>
        await devices.UpdateAsync(id, dto, User.GetUserId(), ct) is { } d ? Ok(d) : NotFound();

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await devices.DeleteAsync(id, User.GetUserId(), ct) ? NoContent() : NotFound();

    [HttpGet("{id:int}/interfaces")]
    public async Task<ActionResult<IReadOnlyList<InterfaceDto>>> Interfaces(int id, CancellationToken ct) =>
        await devices.GetAsync(id, ct) is null ? NotFound() : Ok(await devices.ListInterfacesAsync(id, ct));

    /// <summary>Cihazın metrik serilerini döner (grafik için). Varsayılan aralık: son 1 saat.</summary>
    [HttpGet("{id:int}/metrics")]
    public async Task<ActionResult<IReadOnlyList<MetricSeriesDto>>> Metrics(
        int id, [FromQuery] string? name, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        if (await devices.GetAsync(id, ct) is null) return NotFound();
        var end = to?.ToUniversalTime() ?? DateTime.UtcNow;
        var start = from?.ToUniversalTime() ?? end.AddHours(-1);
        return Ok(await metrics.GetSeriesAsync(id, name, start, end, ct));
    }
}
