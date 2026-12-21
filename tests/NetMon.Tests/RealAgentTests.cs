using Microsoft.Extensions.Logging.Abstractions;
using NetMon.Core.Enums;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Snmp;
using SnmpException = NetMon.Core.Exceptions.SnmpException;

namespace NetMon.Tests;

/// <summary>NETMON_SNMP_TEST_HOST tanımlı değilse testi atlar (gerçek ajan yoksa CI'ı bozmaz).</summary>
public sealed class RealAgentFactAttribute : FactAttribute
{
    public RealAgentFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(RealAgentTests.HostVariable)))
            Skip = $"{RealAgentTests.HostVariable} tanımlı değil; gerçek SNMP ajanı testi atlandı " +
                   "(docker compose -f docker-compose.snmp-test.yml up -d).";
    }
}

/// <summary>
/// Gerçek bir net-snmp (snmpd) ajanına karşı uçtan uca sınama. Ajan ve kimlik bilgileri
/// docker-compose.snmp-test.yml / docker/snmpd/snmpd.conf içinde tanımlıdır (yalnızca test amaçlı).
/// </summary>
public class RealAgentTests
{
    public const string HostVariable = "NETMON_SNMP_TEST_HOST";
    private const string SysName = "1.3.6.1.2.1.1.5.0";
    private const string SysContact = "1.3.6.1.2.1.1.4.0";
    private const string SysLocation = "1.3.6.1.2.1.1.6.0";
    private const string SystemTree = "1.3.6.1.2.1.1";
    private const string TestPassword = "authpass123";
    private const string TestPrivPassword = "privpass123";

    private static readonly SnmpOptions Options = new() { TimeoutMs = 3000, Retries = 1 };

    private static string Host => Environment.GetEnvironmentVariable(HostVariable)!;
    private static int Port => int.TryParse(Environment.GetEnvironmentVariable("NETMON_SNMP_TEST_PORT"), out var p) ? p : 1161;

    private static SharpSnmpClient V2 => new(TestHelpers.Opts(Options), NullLogger<SharpSnmpClient>.Instance);
    private static SharpSnmpV3Client V3 => new(TestHelpers.Opts(Options), NullLogger<SharpSnmpV3Client>.Instance);

    private static SnmpTarget V2Target(string community, SnmpVersion v = SnmpVersion.V2c) => new(Host, Port, v, community);

    private static SnmpTarget V3Target(string user, AuthProtocol? auth = null, string? authPass = null,
        PrivProtocol? priv = null, string? privPass = null) =>
        new(Host, Port, SnmpVersion.V3, null, user, auth, authPass, priv, privPass);

    // ---------- v1 / v2c ----------

    [RealAgentFact]
    public async Task V2c_Get_SysLocationDondurur()
    {
        var result = await V2.GetAsync(V2Target("nmtest-ro"), [SysLocation], default);
        Assert.Contains("NetMon", Assert.Single(result).Value);
    }

    [RealAgentFact]
    public async Task V1_Get_Calisir()
    {
        var result = await V2.GetAsync(V2Target("nmtest-ro", SnmpVersion.V1), [SysLocation], default);
        Assert.Single(result);
    }

    [RealAgentFact]
    public async Task V2c_Walk_SystemAgaciniGezer()
    {
        var result = await V2.WalkAsync(V2Target("nmtest-ro"), SystemTree, default);
        Assert.True(result.Count >= 6);
        Assert.All(result, r => Assert.StartsWith("1.3.6.1.2.1.1.", r.Oid));
    }

    [RealAgentFact]
    public async Task V2c_Set_YazmaCommunitysiIleDegisir_OkumaCommunitysiIleReddedilir()
    {
        var value = $"netmon-{Guid.NewGuid():N}"[..16];
        await V2.SetAsync(V2Target("nmtest-rw"), [new SnmpSetValue(SysContact, "OctetString", value)], default);
        Assert.Equal(value, (await V2.GetAsync(V2Target("nmtest-ro"), [SysContact], default)).Single().Value);

        await Assert.ThrowsAsync<SnmpException>(() =>
            V2.SetAsync(V2Target("nmtest-ro"), [new SnmpSetValue(SysContact, "OctetString", "yetkisiz")], default));
    }

    [RealAgentFact]
    public async Task V2c_YanlisCommunity_SnmpExceptionFirlatir() =>
        await Assert.ThrowsAsync<SnmpException>(() => V2.GetAsync(V2Target("yanlis"), [SysName], default));

    // ---------- v3 ----------

    [RealAgentFact]
    public async Task V3_NoAuthNoPriv_Calisir()
    {
        var result = await V3.GetAsync(V3Target("nm_noauth"), [SysLocation], default);
        Assert.Contains("NetMon", Assert.Single(result).Value);
    }

    [RealAgentFact]
    public async Task V3_AuthNoPriv_Sha_Calisir()
    {
        var result = await V3.GetAsync(V3Target("nm_auth", AuthProtocol.SHA1, TestPassword), [SysLocation], default);
        Assert.Single(result);
    }

    [RealAgentFact]
    public async Task V3_AuthPriv_Sha_Aes128_GetVeWalk()
    {
        var target = V3Target("nm_priv", AuthProtocol.SHA1, TestPassword, PrivProtocol.AES128, TestPrivPassword);
        Assert.Single(await V3.GetAsync(target, [SysLocation], default));

        var walk = await V3.WalkAsync(target, SystemTree, default);
        Assert.True(walk.Count >= 6);
        Assert.All(walk, r => Assert.StartsWith("1.3.6.1.2.1.1.", r.Oid));
    }

    [RealAgentFact]
    public async Task V3_AuthPriv_Md5_Des_Calisir()
    {
        var target = V3Target("nm_md5des", AuthProtocol.MD5, TestPassword, PrivProtocol.DES, TestPrivPassword);
        Assert.Single(await V3.GetAsync(target, [SysLocation], default));
    }

    [RealAgentFact]
    public async Task V3_Sha256_Aes128_Calisir()
    {
        var target = V3Target("nm_sha256", AuthProtocol.SHA256, TestPassword, PrivProtocol.AES128, TestPrivPassword);
        Assert.Single(await V3.GetAsync(target, [SysLocation], default));
    }

    [RealAgentFact]
    public async Task V3_Sha512_Aes256_Calisir()
    {
        var target = V3Target("nm_sha512", AuthProtocol.SHA512, TestPassword, PrivProtocol.AES256, TestPrivPassword);
        Assert.Single(await V3.GetAsync(target, [SysLocation], default));
    }

    [RealAgentFact]
    public async Task V3_Sha384_Aes192_Calisir()
    {
        var target = V3Target("nm_sha384", AuthProtocol.SHA384, TestPassword, PrivProtocol.AES192, TestPrivPassword);
        Assert.Single(await V3.GetAsync(target, [SysLocation], default));
    }

    [RealAgentFact]
    public async Task V3_Set_AuthPriv_ile_Degisir()
    {
        var target = V3Target("nm_priv", AuthProtocol.SHA1, TestPassword, PrivProtocol.AES128, TestPrivPassword);
        var value = $"v3-{Guid.NewGuid():N}"[..12];
        await V3.SetAsync(target, [new SnmpSetValue(SysContact, "OctetString", value)], default);
        Assert.Equal(value, (await V3.GetAsync(target, [SysContact], default)).Single().Value);
    }

    [RealAgentFact]
    public async Task V3_YanlisAuthParolasi_SnmpExceptionFirlatir() =>
        await Assert.ThrowsAsync<SnmpException>(() =>
            V3.GetAsync(V3Target("nm_auth", AuthProtocol.SHA1, "yanlisparola99"), [SysLocation], default));

    [RealAgentFact]
    public async Task V3_YanlisKullanici_SnmpExceptionFirlatir() =>
        await Assert.ThrowsAsync<SnmpException>(() =>
            V3.GetAsync(V3Target("yok_boyle_biri", AuthProtocol.SHA1, TestPassword), [SysLocation], default));

    [RealAgentFact]
    public async Task V3_ReadOnlyKullanici_SetEdemez() =>
        await Assert.ThrowsAsync<SnmpException>(() =>
            V3.SetAsync(V3Target("nm_auth", AuthProtocol.SHA1, TestPassword),
                [new SnmpSetValue(SysContact, "OctetString", "yetkisiz")], default));
}
