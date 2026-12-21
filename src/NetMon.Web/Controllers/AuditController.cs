using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Dtos;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AuditController(ApiClient api) : AppController(api)
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await Api.GetAsync<List<AuditLogDto>>("api/v1/dashboard/audit?take=200", ct);
        if (!result.Success) Error(result.Error ?? "Denetim kayıtları alınamadı.");
        return View(result.Data ?? []);
    }
}
