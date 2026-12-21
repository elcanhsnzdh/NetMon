using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Dtos;
using NetMon.Core.Enums;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController(ApiClient api) : AppController(api)
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await Api.GetAsync<List<UserDto>>("api/v1/users", ct);
        if (!result.Success) Error(result.Error ?? "Kullanıcılar alınamadı.");
        return View(result.Data ?? []);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateDto model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            Error("Kullanıcı adı en az 3, parola en az 8 karakter olmalıdır.");
            return RedirectToAction(nameof(Index));
        }
        var result = await Api.PostAsync<UserDto>("api/v1/users", model, ct);
        if (result.Success) Success("Kullanıcı eklendi."); else Error(result.Error ?? "Kullanıcı eklenemedi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, UserRole role, bool isActive, string? newPassword, CancellationToken ct)
    {
        var result = await Api.PutAsync($"api/v1/users/{id}",
            new UserUpdateDto { Role = role, IsActive = isActive, NewPassword = string.IsNullOrEmpty(newPassword) ? null : newPassword }, ct);
        if (result.Success) Success("Kullanıcı güncellendi."); else Error(result.Error ?? "Kullanıcı güncellenemedi.");
        return RedirectToAction(nameof(Index));
    }
}
