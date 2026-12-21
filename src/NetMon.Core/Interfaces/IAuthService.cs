using NetMon.Core.Dtos;

namespace NetMon.Core.Interfaces;

public interface IAuthService
{
    /// <summary>Başarısızsa null döner.</summary>
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct);
}
