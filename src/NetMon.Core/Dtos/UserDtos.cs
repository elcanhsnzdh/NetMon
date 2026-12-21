using System.ComponentModel.DataAnnotations;
using NetMon.Core.Enums;

namespace NetMon.Core.Dtos;

public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserCreateDto
{
    [Required, StringLength(100, MinimumLength = 3)] public string Username { get; set; } = string.Empty;
    [Required, StringLength(200, MinimumLength = 8)] public string Password { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Viewer;
}

/// <summary>Kullanıcı güncelleme; NewPassword boşsa parola değişmez.</summary>
public class UserUpdateDto
{
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    [StringLength(200, MinimumLength = 8)] public string? NewPassword { get; set; }
}
