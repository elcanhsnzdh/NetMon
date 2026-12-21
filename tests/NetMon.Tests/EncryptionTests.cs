using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Infrastructure.Security;

namespace NetMon.Tests;

/// <summary>Gizli alanların (community, v3 parolaları) şifrelenmesi.</summary>
public class EncryptionTests
{
    private static string RandomKey(byte seed) => Convert.ToBase64String(Enumerable.Repeat(seed, 32).ToArray());

    [Fact]
    public void Protect_Unprotect_GeriDondurur()
    {
        var p = TestHelpers.NewProtector();
        var enc = p.Protect("süper-gizli/Parola 123");
        Assert.StartsWith(p.CurrentPrefix, enc);
        Assert.DoesNotContain("gizli", enc);
        Assert.Equal("süper-gizli/Parola 123", p.Unprotect(enc));
    }

    [Fact]
    public void Protect_AyniMetinIcinHerSeferFarkliCikti()
    {
        var p = TestHelpers.NewProtector();
        Assert.NotEqual(p.Protect("public"), p.Protect("public"));
    }

    [Fact]
    public void Unprotect_SifrelenmemisEskiDeger_OlduguGibiDoner()
    {
        var p = TestHelpers.NewProtector();
        Assert.Equal("public", p.Unprotect("public"));
        Assert.False(p.IsCurrent("public"));
    }

    [Fact]
    public void Unprotect_DegistirilmisVeri_Reddedilir()
    {
        var p = TestHelpers.NewProtector();
        var enc = p.Protect("public");
        var tampered = enc[..^4] + (enc[^4] == 'A' ? "BBB=" : "AAA=");
        Assert.Throws<CryptographicException>(() => p.Unprotect(tampered));
    }

    [Fact]
    public void Unprotect_YanlisAnahtar_HataMesajiDegeriSizdirmaz()
    {
        var enc = TestHelpers.NewProtector(RandomKey(7)).Protect("cok-gizli-deger");
        var ex = Assert.Throws<CryptographicException>(() => TestHelpers.NewProtector(RandomKey(9)).Unprotect(enc));
        Assert.DoesNotContain("cok-gizli-deger", ex.Message);
    }

    [Fact]
    public void AnahtarRotasyonu_EskiAnahtarlaSifrelenmisDegerCozulur_VeGuncelDegildirIsaretlenir()
    {
        var oldKey = RandomKey(1);
        var enc = TestHelpers.NewProtector(oldKey).Protect("public");

        var rotated = TestHelpers.NewProtector(RandomKey(2), oldKey);
        Assert.Equal("public", rotated.Unprotect(enc));
        Assert.False(rotated.IsCurrent(enc));
        Assert.True(rotated.IsCurrent(rotated.Protect("public")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("kisa")]
    [InlineData("bu-base64-degil-!!!")]
    public void GecersizAnahtar_UygulamaBaslamaz(string key) =>
        Assert.Throws<InvalidOperationException>(() => TestHelpers.NewProtector(key));

    [Theory]
    [InlineData(nameof(Device.SnmpCommunity))]
    [InlineData(nameof(Device.SnmpWriteCommunity))]
    [InlineData(nameof(Device.AuthPassword))]
    [InlineData(nameof(Device.PrivPassword))]
    public void GizliAlanlar_ModeldeSifreleyiciyeBaglidir(string property)
    {
        // Not: InMemory sağlayıcısı dönüştürücüleri depolamada uygulamaz; saklama biçimi gerçek PostgreSQL ile ayrıca doğrulanmıştır.
        using var db = TestHelpers.NewDb();
        var converter = db.Model.FindEntityType(typeof(Device))!.FindProperty(property)!.GetValueConverter();
        Assert.NotNull(converter);

        var stored = (string)converter.ConvertToProvider("gizli-deger")!;
        Assert.StartsWith("enc:v1:", stored);
        Assert.DoesNotContain("gizli-deger", stored);
        Assert.Equal("gizli-deger", converter.ConvertFromProvider(stored));
    }

    [Fact]
    public void SirOlmayanAlanlar_SifrelenmezVeProtectorYoksaDonusturucuYoktur()
    {
        using var db = TestHelpers.NewDb();
        Assert.Null(db.Model.FindEntityType(typeof(Device))!.FindProperty(nameof(Device.SnmpV3Username))!.GetValueConverter());

        using var raw = TestHelpers.NewRawDb(Guid.NewGuid().ToString());
        Assert.Null(raw.Model.FindEntityType(typeof(Device))!.FindProperty(nameof(Device.SnmpCommunity))!.GetValueConverter());
    }

    [Fact]
    public async Task Varlik_DuzMetinYazilirVeOkunur_Seffaf()
    {
        var name = Guid.NewGuid().ToString();
        await using (var db = TestHelpers.NewDb(name))
        {
            db.Devices.Add(new Device { Name = "R1", IpAddress = "10.9.9.1", SnmpCommunity = "okuma-secret", AuthPassword = "auth-secret-1" });
            await db.SaveChangesAsync();
        }
        await using var db2 = TestHelpers.NewDb(name);
        var dev = await db2.Devices.SingleAsync();
        Assert.Equal("okuma-secret", dev.SnmpCommunity);
        Assert.Equal("auth-secret-1", dev.AuthPassword);
    }

    [Fact]
    public async Task NullDegerler_NullKalir()
    {
        var name = Guid.NewGuid().ToString();
        await using (var db = TestHelpers.NewDb(name))
        {
            db.Devices.Add(new Device { Name = "R2", IpAddress = "10.9.9.2", SnmpCommunity = null });
            await db.SaveChangesAsync();
        }
        await using var db2 = TestHelpers.NewDb(name);
        Assert.Null((await db2.Devices.SingleAsync()).SnmpCommunity);
    }
}
