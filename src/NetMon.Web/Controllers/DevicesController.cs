using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Dtos;
using NetMon.Web.Models;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

public class DevicesController(ApiClient api) : AppController(api)
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await Api.GetAsync<List<DeviceDto>>("api/v1/devices", ct);
        if (!result.Success) Error(result.Error ?? "Cihazlar alınamadı.");
        return View(result.Data ?? []);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var device = await Api.GetAsync<DeviceDto>($"api/v1/devices/{id}", ct);
        if (!device.Success || device.Data is null)
        {
            Error(device.Error ?? "Cihaz bulunamadı.");
            return RedirectToAction(nameof(Index));
        }
        var ifaces = await Api.GetAsync<List<InterfaceDto>>($"api/v1/devices/{id}/interfaces", ct);
        return View(new DeviceDetailsViewModel { Device = device.Data, Interfaces = ifaces.Data ?? [] });
    }

    /// <summary>Grafik için metrik serilerini JSON olarak döner (API'ye aktarım).</summary>
    [HttpGet]
    public async Task<IActionResult> MetricsData(int id, string? name, int hours = 1, CancellationToken ct = default)
    {
        hours = Math.Clamp(hours, 1, 24 * 30);
        var to = DateTime.UtcNow;
        var from = to.AddHours(-hours);
        var query = $"?from={Uri.EscapeDataString(from.ToString("o"))}&to={Uri.EscapeDataString(to.ToString("o"))}";
        if (!string.IsNullOrWhiteSpace(name)) query += $"&name={Uri.EscapeDataString(name)}";

        var result = await Api.GetAsync<List<MetricSeriesDto>>($"api/v1/devices/{id}/metrics{query}", ct);
        return result.Success ? Json(result.Data ?? []) : StatusCode((int)result.Status, new { error = result.Error });
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View("Form", new DeviceSaveDto());

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DeviceSaveDto model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", model);
        var result = await Api.PostAsync<DeviceDto>("api/v1/devices", model, ct);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Cihaz eklenemedi.");
            return View("Form", model);
        }
        Success("Cihaz eklendi.");
        return RedirectToAction(nameof(Details), new { id = result.Data!.Id });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var result = await Api.GetAsync<DeviceDto>($"api/v1/devices/{id}", ct);
        if (!result.Success || result.Data is null)
        {
            Error(result.Error ?? "Cihaz bulunamadı.");
            return RedirectToAction(nameof(Index));
        }
        var d = result.Data;
        ViewBag.DeviceId = id;
        ViewBag.HasCommunity = d.HasCommunity;
        ViewBag.HasWriteCommunity = d.HasWriteCommunity;
        return View("Form", new DeviceSaveDto
        {
            Name = d.Name, IpAddress = d.IpAddress, SnmpVersion = d.SnmpVersion, SnmpV3Username = d.SnmpV3Username,
            AuthProtocol = d.AuthProtocol, PrivProtocol = d.PrivProtocol, PollIntervalSec = d.PollIntervalSec
        });
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DeviceSaveDto model, CancellationToken ct)
    {
        ViewBag.DeviceId = id;
        if (!ModelState.IsValid) return View("Form", model);
        var result = await Api.PutAsync($"api/v1/devices/{id}", model, ct);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Cihaz güncellenemedi.");
            return View("Form", model);
        }
        Success("Cihaz güncellendi.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await Api.DeleteAsync($"api/v1/devices/{id}", ct);
        if (result.Success) Success("Cihaz silindi."); else Error(result.Error ?? "Cihaz silinemedi.");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Discover(int id, CancellationToken ct)
    {
        var result = await Api.PostAsync($"api/v1/devices/{id}/snmp/discover-interfaces", null, ct);
        if (result.Success) Success("Arayüz keşfi tamamlandı."); else Error(result.Error ?? "Arayüz keşfi başarısız.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PollNow(int id, CancellationToken ct)
    {
        var result = await Api.PostAsync($"api/v1/devices/{id}/snmp/poll", null, ct);
        if (result.Success) Success("Cihaz yoklandı."); else Error(result.Error ?? "Cihaz yoklanamadı.");
        return RedirectToAction(nameof(Details), new { id });
    }
}
