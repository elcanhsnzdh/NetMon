using NetMon.Core.Enums;

namespace NetMon.Core.Entities;

/// <summary>Uygulama kullanıcısı.</summary>
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;

    /// <summary>PasswordHasher ile üretilmiş hash; asla düz metin tutulmaz ve loglanmaz.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Viewer;
    public bool IsActive { get; set; } = true;

    /// <summary>Oluşturulma zamanı (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}
