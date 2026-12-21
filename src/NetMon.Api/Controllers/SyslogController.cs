using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Api.Auth;
using NetMon.Core.Dtos;
using NetMon.Core.Interfaces;

namespace NetMon.Api.Controllers;

[ApiController]
[Route("api/v1/syslog")]
[Authorize(Roles = Roles.AdminOrViewer)]
public class SyslogController(ISyslogService syslog) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResultDto<SyslogMessageDto>>> Query([FromQuery] SyslogQueryDto query, CancellationToken ct) =>
        Ok(await syslog.QueryAsync(query, ct));
}
