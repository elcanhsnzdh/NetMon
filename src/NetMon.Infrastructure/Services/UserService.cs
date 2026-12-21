using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NetMon.Core.Dtos;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Core.Exceptions;
using NetMon.Core.Interfaces;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

public class UserService(NetMonDbContext db, IPasswordHasher<User> hasher) : IUserService
{
    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct) =>
        (await db.Users.AsNoTracking().OrderBy(u => u.Username).ToListAsync(ct)).Select(ToDto).ToList();

    public async Task<UserDto> CreateAsync(UserCreateDto dto, int actingUserId, CancellationToken ct)
    {
        var username = dto.Username.Trim();
        if (await db.Users.AnyAsync(u => u.Username == username, ct))
            throw new ConflictException($"'{username}' kullanıcı adı zaten kullanılıyor.");

        var user = new User { Username = username, Role = dto.Role, IsActive = true, CreatedAt = DateTime.UtcNow };
        user.PasswordHash = hasher.HashPassword(user, dto.Password);
        db.Users.Add(user);
        db.Audit(actingUserId, "UserCreate", $"{username} ({dto.Role})");
        await db.SaveChangesAsync(ct);
        return ToDto(user);
    }

    public async Task<UserDto?> UpdateAsync(int id, UserUpdateDto dto, int actingUserId, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return null;

        // Sistemde en az bir aktif Admin kalmalı (kendini kilitleme dahil)
        var losesAdmin = user.Role == UserRole.Admin && user.IsActive && (dto.Role != UserRole.Admin || !dto.IsActive);
        if (losesAdmin && !await db.Users.AnyAsync(u => u.Id != id && u.Role == UserRole.Admin && u.IsActive, ct))
            throw new InvalidRequestException("Son aktif yönetici pasifleştirilemez veya rolü düşürülemez.");

        user.Role = dto.Role;
        user.IsActive = dto.IsActive;
        if (!string.IsNullOrEmpty(dto.NewPassword)) user.PasswordHash = hasher.HashPassword(user, dto.NewPassword);

        db.Audit(actingUserId, "UserUpdate", $"{user.Username} ({user.Role}, {(user.IsActive ? "aktif" : "pasif")})");
        await db.SaveChangesAsync(ct);
        return ToDto(user);
    }

    private static UserDto ToDto(User u) => new()
    {
        Id = u.Id, Username = u.Username, Role = u.Role, IsActive = u.IsActive, CreatedAt = u.CreatedAt
    };
}
