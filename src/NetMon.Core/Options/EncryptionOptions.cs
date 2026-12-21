namespace NetMon.Core.Options;

/// <summary>Gizli alanların (community, SNMPv3 parolaları) veritabanında şifrelenmesi için ayarlar (appsettings: "Encryption").</summary>
public class EncryptionOptions
{
    public const string SectionName = "Encryption";

    /// <summary>AES-256 anahtarı (Base64, tam 32 bayt). user-secrets veya Encryption__Key ortam değişkeni ile verilmelidir.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Anahtar değişimi (rotasyon) için eski anahtarlar: yalnızca çözmek için kullanılır, yeni kayıtlar Key ile yazılır.</summary>
    public string[] PreviousKeys { get; set; } = [];
}
