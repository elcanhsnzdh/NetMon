using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Dtos;
using NetMon.Web.Models;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

public class SyslogController(ApiClient api) : AppController(api)
{
    public async Task<IActionResult> Index([FromQuery] SyslogQueryDto query, CancellationToken ct)
    {
        var qs = new List<string> { $"page={Math.Max(1, query.Page)}", $"pageSize={Math.Clamp(query.PageSize, 10, 200)}" };
        if (query.DeviceId is { } d) qs.Add($"deviceId={d}");
        if (query.MaxSeverity is { } s) qs.Add($"maxSeverity={s}");
        if (!string.IsNullOrWhiteSpace(query.Search)) qs.Add($"search={Uri.EscapeDataString(query.Search)}");

        var result = await Api.GetAsync<PagedResultDto<SyslogMessageDto>>($"api/v1/syslog?{string.Join('&', qs)}", ct);
        if (!result.Success) Error(result.Error ?? "Syslog kayıtları alınamadı.");
        var devices = (await Api.GetAsync<List<DeviceDto>>("api/v1/devices", ct)).Data ?? [];
        return View(new SyslogViewModel { Query = query, Result = result.Data ?? new(), Devices = devices });
    }
}
