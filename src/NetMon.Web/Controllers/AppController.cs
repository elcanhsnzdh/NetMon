using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NetMon.Web.Services;

namespace NetMon.Web.Controllers;

/// <summary>Tüm denetleyicilerin tabanı: API istemcisi, bildirim yardımcıları ve oturum süresi dolumu yönetimi.</summary>
[Authorize]
public abstract class AppController(ApiClient api) : Controller
{
    protected ApiClient Api { get; } = api;

    protected void Success(string message) => TempData["Success"] = message;
    protected void Error(string message) => TempData["Error"] = message;

    public override void OnActionExecuted(ActionExecutedContext context)
    {
        // API 401 döndüyse (belirteç süresi doldu) oturumu kapatıp girişe yönlendir
        if (HttpContext.Items.ContainsKey(ApiClient.UnauthorizedKey))
            context.Result = RedirectToAction("SessionExpired", "Account");
        base.OnActionExecuted(context);
    }
}
