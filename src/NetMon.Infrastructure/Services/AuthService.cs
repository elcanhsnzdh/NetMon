using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using NetMon.Core.Dtos;
using NetMon.Core.Entities;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

/// <summary>Kullanıcı doğrulama ve JWT üretimi.</summary>
public class AuthService(
    NetMonDbContext db,
    IPasswordHasher<User> hasher,
    IOptions<JwtOptions> jwtOptions,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == request.Username, ct);
        if (user is null || !user.IsActive)
        {
            logger.LogWarning("Başarısız giriş denemesi: kullanıcı bulunamadı veya pasif ({Username})", request.Username);
            return null;
        }

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Başarısız giriş denemesi: parola hatalı ({Username})", request.Username);
            return null;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, request.Password);
            await db.SaveChangesAsync(ct);
        }

        var expires = DateTime.UtcNow.AddMinutes(_jwt.ExpireMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            ]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)), SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        logger.LogInformation("Kullanıcı giriş yaptı: {Username}", user.Username);

        return new LoginResponseDto { Token = token, ExpiresAt = expires, Username = user.Username, Role = user.Role };
    }
}
