using NetMon.Core.Dtos;

namespace NetMon.Core.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct);
    Task<UserDto> CreateAsync(UserCreateDto dto, int actingUserId, CancellationToken ct);
    Task<UserDto?> UpdateAsync(int id, UserUpdateDto dto, int actingUserId, CancellationToken ct);
}
