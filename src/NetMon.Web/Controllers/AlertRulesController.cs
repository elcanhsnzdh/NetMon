using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Dtos;
using NetMon.Web.Models;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

public class AlertRulesController(ApiClient api) : AppController(api)
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await Api.GetAsync<List<AlertRuleDto>>("api/v1/alert-rules", ct);
        if (!result.Success) Error(result.Error ?? "Kurallar alınamadı.");
        return View(result.Data ?? []);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View("Form", new AlertRuleFormViewModel { Devices = await LoadDevicesAsync(ct) });

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AlertRuleFormViewModel model, CancellationToken ct)
    {
        model.Devices = await LoadDevicesAsync(ct);
        if (!ModelState.IsValid) return View("Form", model);
        var result = await Api.PostAsync<AlertRuleDto>("api/v1/alert-rules", model.Rule, ct);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Kural eklenemedi.");
            return View("Form", model);
        }
        Success("Alarm kuralı eklendi.");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var result = await Api.GetAsync<AlertRuleDto>($"api/v1/alert-rules/{id}", ct);
        if (!result.Success || result.Data is null)
        {
            Error(result.Error ?? "Kural bulunamadı.");
            return RedirectToAction(nameof(Index));
        }
        var r = result.Data;
        return View("Form", new AlertRuleFormViewModel
        {
            Id = id,
            Devices = await LoadDevicesAsync(ct),
            Rule = new AlertRuleSaveDto
            {
                Name = r.Name, Type = r.Type, DeviceId = r.DeviceId, MetricName = r.MetricName, Oid = r.Oid,
                Operator = r.Operator, Threshold = r.Threshold, Keyword = r.Keyword, MinSeverity = r.MinSeverity, IsEnabled = r.IsEnabled
            }
        });
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AlertRuleFormViewModel model, CancellationToken ct)
    {
        model.Id = id;
        model.Devices = await LoadDevicesAsync(ct);
        if (!ModelState.IsValid) return View("Form", model);
        var result = await Api.PutAsync($"api/v1/alert-rules/{id}", model.Rule, ct);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Kural güncellenemedi.");
            return View("Form", model);
        }
        Success("Alarm kuralı güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await Api.DeleteAsync($"api/v1/alert-rules/{id}", ct);
        if (result.Success) Success("Alarm kuralı silindi."); else Error(result.Error ?? "Kural silinemedi.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IReadOnlyList<DeviceDto>> LoadDevicesAsync(CancellationToken ct) =>
        (await Api.GetAsync<List<DeviceDto>>("api/v1/devices", ct)).Data ?? [];
}
