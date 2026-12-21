using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Dtos;
using NetMon.Web.Models;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

public class SnmpToolsController(ApiClient api) : AppController(api)
{
    [HttpGet]
    public async Task<IActionResult> Index(int? deviceId, CancellationToken ct) =>
        View(new SnmpToolViewModel { DeviceId = deviceId, Devices = await LoadDevicesAsync(ct) });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SnmpToolViewModel model, CancellationToken ct)
    {
        model.Devices = await LoadDevicesAsync(ct);
        if (model.DeviceId is null || string.IsNullOrWhiteSpace(model.Oid))
        {
            Error("Cihaz ve OID seçmelisiniz.");
            return View(model);
        }

        var basePath = $"api/v1/devices/{model.DeviceId}/snmp";
        if (model.Operation == "set")
        {
            // SET yalnızca Admin: arayüz de sunucu tarafında kontrol eder
            if (!User.IsInRole("Admin")) return Forbid();
            var set = await Api.PostAsync($"{basePath}/set",
                new SnmpSetRequestDto { Oid = model.Oid, Type = model.SetType, Value = model.SetValue ?? string.Empty }, ct);
            if (set.Success) Success("SNMP SET başarılı."); else Error(set.Error ?? "SNMP SET başarısız.");
            return View(model);
        }

        var path = model.Operation == "get" ? "get" : "walk";
        var result = await Api.PostAsync<List<SnmpValueDto>>($"{basePath}/{path}", new SnmpOidRequestDto { Oid = model.Oid }, ct);
        if (result.Success) model.Results = result.Data ?? []; else Error(result.Error ?? "SNMP isteği başarısız.");
        return View(model);
    }

    private async Task<IReadOnlyList<DeviceDto>> LoadDevicesAsync(CancellationToken ct) =>
        (await Api.GetAsync<List<DeviceDto>>("api/v1/devices", ct)).Data ?? [];
}
