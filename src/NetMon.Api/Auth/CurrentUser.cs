using System.Security.Claims;

namespace NetMon.Api.Auth;

/// <summary>JWT'den oturum açmış kullanıcı bilgisini okur.</summary>
public static class CurrentUser
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new UnauthorizedAccessException("Kullanıcı kimliği belirteçte bulunamadı.");
}
