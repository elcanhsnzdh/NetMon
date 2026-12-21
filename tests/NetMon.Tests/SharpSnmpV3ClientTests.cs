using Microsoft.Extensions.Logging.Abstractions;
using NetMon.Core.Enums;
using NetMon.Core.Exceptions;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Snmp;

namespace NetMon.Tests;

/// <summary>SNMPv3 yapılandırma doğrulaması (ağa çıkmadan).</summary>
public class SharpSnmpV3ClientTests
{
    private static SharpSnmpV3Client NewClient() =>
        new(TestHelpers.Opts(new SnmpOptions { TimeoutMs = 200, Retries = 0 }), NullLogger<SharpSnmpV3Client>.Instance);

    private static SnmpTarget Target(string? user = "u", AuthProtocol? a = null, string? ap = null, PrivProtocol? p = null, string? pp = null) =>
        new("127.0.0.1", 9, SnmpVersion.V3, null, user, a, ap, p, pp);

    [Fact]
    public void Supports_YalnizcaV3()
    {
        var c = NewClient();
        Assert.True(c.Supports(SnmpVersion.V3));
        Assert.False(c.Supports(SnmpVersion.V2c));
        Assert.False(c.Supports(SnmpVersion.V1));
    }

    [Fact]
    public void Factory_V3Icin_V3IstemcisiniSecer()
    {
        var factory = new SnmpClientFactory([new SharpSnmpClient(TestHelpers.Opts(new SnmpOptions()), NullLogger<SharpSnmpClient>.Instance), NewClient()]);
        Assert.IsType<SharpSnmpV3Client>(factory.GetClient(SnmpVersion.V3));
        Assert.IsType<SharpSnmpClient>(factory.GetClient(SnmpVersion.V2c));
    }

    [Theory]
    [InlineData(AuthProtocol.MD5)]
    [InlineData(AuthProtocol.SHA1)]
    [InlineData(AuthProtocol.SHA256)]
    [InlineData(AuthProtocol.SHA384)]
    [InlineData(AuthProtocol.SHA512)]
    public void BuildPrivacy_TumAuthProtokolleri_Kurulur(AuthProtocol auth) =>
        Assert.NotNull(SharpSnmpV3Client.BuildPrivacy(Target(a: auth, ap: "authpass123")));

    [Theory]
    [InlineData(PrivProtocol.DES)]
    [InlineData(PrivProtocol.AES128)]
    [InlineData(PrivProtocol.AES192)]
    [InlineData(PrivProtocol.AES256)]
    public void BuildPrivacy_TumPrivProtokolleri_Kurulur(PrivProtocol priv) =>
        Assert.NotNull(SharpSnmpV3Client.BuildPrivacy(Target(a: AuthProtocol.SHA1, ap: "authpass123", p: priv, pp: "privpass123")));

    [Fact]
    public void BuildPrivacy_NoAuthNoPriv_Kurulur() =>
        Assert.NotNull(SharpSnmpV3Client.BuildPrivacy(Target()));

    [Fact]
    public void BuildPrivacy_KullaniciAdiYoksa_Reddeder() =>
        Assert.Throws<InvalidRequestException>(() => SharpSnmpV3Client.BuildPrivacy(Target(user: " ")));

    [Fact]
    public void BuildPrivacy_AuthOlmadanPriv_Reddeder() =>
        Assert.Throws<InvalidRequestException>(() =>
            SharpSnmpV3Client.BuildPrivacy(Target(p: PrivProtocol.AES128, pp: "privpass123")));

    [Theory]
    [InlineData(null)]
    [InlineData("kisa")]
    public void BuildPrivacy_KisaAuthParolasi_Reddeder(string? password) =>
        Assert.Throws<InvalidRequestException>(() =>
            SharpSnmpV3Client.BuildPrivacy(Target(a: AuthProtocol.SHA1, ap: password)));

    [Fact]
    public void BuildPrivacy_KisaPrivParolasi_Reddeder() =>
        Assert.Throws<InvalidRequestException>(() =>
            SharpSnmpV3Client.BuildPrivacy(Target(a: AuthProtocol.SHA1, ap: "authpass123", p: PrivProtocol.AES128, pp: "kisa")));

    [Fact]
    public async Task GetAsync_GecersizYapilandirma_AgaCikmadanInvalidRequestFirlatir() =>
        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            NewClient().GetAsync(Target(user: null), ["1.3.6.1.2.1.1.5.0"], default));
}
