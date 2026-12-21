using System.ComponentModel.DataAnnotations;
using NetMon.Core.Enums;

namespace NetMon.Core.Dtos;

public class LoginRequestDto
{
    [Required] public string Username { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string Username { get; set; } = string.Empty;
    public UserRole Role { get; set; }
}
