namespace NetMon.Core.Options;

/// <summary>İlk yönetici hesabı (appsettings: "Seed"). Parola user-secrets ile verilmelidir.</summary>
public class SeedOptions
{
    public const string SectionName = "Seed";

    public string AdminUsername { get; set; } = "admin";
    public string AdminPassword { get; set; } = string.Empty;
}
