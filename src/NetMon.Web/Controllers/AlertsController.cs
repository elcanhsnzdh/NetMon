using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Dtos;
using NetMon.Web.Models;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

public class AlertsController(ApiClient api) : AppController(api)
{
    public async Task<IActionResult> Index(bool? acknowledged, int page = 1, CancellationToken ct = default)
    {
        var path = $"api/v1/alerts?page={Math.Max(1, page)}&pageSize=50" + (acknowledged is { } a ? $"&acknowledged={a.ToString().ToLowerInvariant()}" : "");
        var result = await Api.GetAsync<PagedResultDto<AlertDto>>(path, ct);
        if (!result.Success) Error(result.Error ?? "Alarmlar alınamadı.");
        return View(new AlertsViewModel { Acknowledged = acknowledged, Result = result.Data ?? new() });
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Acknowledge(long id, string? returnUrl, CancellationToken ct)
    {
        var result = await Api.PostAsync($"api/v1/alerts/{id}/acknowledge", null, ct);
        if (result.Success) Success("Alarm onaylandı."); else Error(result.Error ?? "Alarm onaylanamadı.");
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}
