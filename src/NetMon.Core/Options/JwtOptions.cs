namespace NetMon.Core.Options;

/// <summary>JWT ayarları (appsettings: "Jwt").</summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "NetMon";
    public string Audience { get; set; } = "NetMon.Clients";

    /// <summary>İmza anahtarı; user-secrets veya ortam değişkeni ile geçersiz kılınmalıdır.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpireMinutes { get; set; } = 60;
}
