using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Dtos;
using NetMon.Web.Models;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

public class HomeController(ApiClient api) : AppController(api)
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await Api.GetAsync<DashboardDto>("api/v1/dashboard", ct);
        if (!result.Success) Error(result.Error ?? "Panel verisi alınamadı.");
        return View(result.Data ?? new DashboardDto());
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
