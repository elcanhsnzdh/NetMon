using Lextm.SharpSnmpLib;
using Microsoft.Extensions.Logging.Abstractions;
using NetMon.Core.Enums;
using NetMon.Core.Exceptions;
using SnmpException = NetMon.Core.Exceptions.SnmpException;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Snmp;

namespace NetMon.Tests;

/// <summary>SharpSnmpClient'ı gerçek UDP üzerinden sahte bir ajana karşı sınar.</summary>
public class SharpSnmpClientTests
{
    private static SharpSnmpClient NewClient(int retries = 0) =>
        new(TestHelpers.Opts(new SnmpOptions { TimeoutMs = 400, Retries = retries }), NullLogger<SharpSnmpClient>.Instance);

    private static SnmpTarget Target(FakeSnmpAgent a, SnmpVersion v = SnmpVersion.V2c, string? community = null) =>
        new("127.0.0.1", a.Port, v, community ?? a.Community);

    private static FakeSnmpAgent NewAgent()
    {
        var agent = new FakeSnmpAgent();
        agent.Add("1.3.6.1.2.1.1.3.0", new TimeTicks(4242));
        agent.Add("1.3.6.1.2.1.1.5.0", new OctetString("router1"));
        agent.Add("1.3.6.1.2.1.2.2.1.2.1", new OctetString("Gi0/1"));
        agent.Add("1.3.6.1.2.1.2.2.1.2.2", new OctetString("Gi0/2"));
        agent.Add("1.3.6.1.2.1.2.2.1.10.1", new Counter32(5000));
        return agent;
    }

    [Theory]
    [InlineData(SnmpVersion.V1)]
    [InlineData(SnmpVersion.V2c)]
    public async Task Get_DegerleriDondurur(SnmpVersion version)
    {
        using var agent = NewAgent();
        var result = await NewClient().GetAsync(Target(agent, version), ["1.3.6.1.2.1.1.3.0", "1.3.6.1.2.1.1.5.0"], default);

        Assert.Equal(2, result.Count);
        Assert.Equal("4242", result.Single(r => r.Oid == "1.3.6.1.2.1.1.3.0").Value);
        Assert.Equal("router1", result.Single(r => r.Oid == "1.3.6.1.2.1.1.5.0").Value);
    }

    [Fact]
    public async Task Get_OlmayanOid_AtlanirHataVermez()
    {
        using var agent = NewAgent();
        var result = await NewClient().GetAsync(Target(agent), ["1.3.6.1.2.1.1.3.0", "1.3.6.1.9.9.9.0"], default);
        Assert.Single(result);
    }

    [Theory]
    [InlineData(SnmpVersion.V1)]
    [InlineData(SnmpVersion.V2c)]
    public async Task Walk_YalnizcaAltAgaciDondurur(SnmpVersion version)
    {
        using var agent = NewAgent();
        var result = await NewClient().WalkAsync(Target(agent, version), "1.3.6.1.2.1.2.2.1.2", default);

        Assert.Equal(["Gi0/1", "Gi0/2"], result.Select(r => r.Value).ToArray());
    }

    [Fact]
    public async Task Set_DegeriAjandaDegistirir()
    {
        using var agent = NewAgent();
        await NewClient().SetAsync(Target(agent), [new SnmpSetValue("1.3.6.1.2.1.1.5.0", "OctetString", "yeni-ad")], default);
        Assert.Equal("yeni-ad", agent.Get("1.3.6.1.2.1.1.5.0")!.ToString());
    }

    [Fact]
    public async Task YanlisCommunity_ZamanAsimiSnmpExceptionFirlatir()
    {
        using var agent = NewAgent();
        await Assert.ThrowsAsync<SnmpException>(() =>
            NewClient().GetAsync(Target(agent, community: "yanlis"), ["1.3.6.1.2.1.1.3.0"], default));
    }

    [Fact]
    public async Task GecersizOid_InvalidRequestException()
    {
        using var agent = NewAgent();
        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            NewClient().GetAsync(Target(agent), ["bu-bir-oid-degil"], default));
    }

    [Fact]
    public async Task GecersizSetDegeri_InvalidRequestException()
    {
        using var agent = NewAgent();
        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            NewClient().SetAsync(Target(agent), [new SnmpSetValue("1.3.6.1.2.1.1.5.0", "Integer", "sayi-degil")], default));
    }

    [Fact]
    public async Task Retry_YenidenDener()
    {
        // Ajan yok (kapalı port): tüm denemeler tükenince SnmpException
        var client = NewClient(retries: 1);
        var target = new SnmpTarget("127.0.0.1", 1, SnmpVersion.V2c, "public");
        await Assert.ThrowsAsync<SnmpException>(() => client.GetAsync(target, ["1.3.6.1.2.1.1.3.0"], default));
    }
}
