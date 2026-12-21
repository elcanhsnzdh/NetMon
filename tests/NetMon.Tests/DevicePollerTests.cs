using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NetMon.Core.Entities;
using NetMon.Core.Exceptions;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.Services;

namespace NetMon.Tests;

public class DevicePollerTests
{
    private static DevicePoller Create(NetMon.Infrastructure.Data.NetMonDbContext db, FakeSnmpClient client) =>
        new(db, new FakeClientFactory(client), TestHelpers.Opts(new SnmpOptions()), NullLogger<DevicePoller>.Instance);

    [Fact]
    public async Task BasariliYoklama_CihazUpOlur_MetrikKaydedilir()
    {
        var db = TestHelpers.NewDb();
        var device = TestHelpers.NewDevice();
        device.Interfaces.Add(new DeviceInterface { IfIndex = 1, IfDescr = "Gi0/1" });
        db.Devices.Add(device);
        await db.SaveChangesAsync();

        var client = new FakeSnmpClient
        {
            OnGet = _ => [new SnmpVarBind("1.3.6.1.2.1.1.3.0", "TimeTicks", "123456")],
            OnWalk = oid => oid switch
            {
                "1.3.6.1.2.1.2.2.1.8" => [new SnmpVarBind("1.3.6.1.2.1.2.2.1.8.1", "Integer32", "1")],
                "1.3.6.1.2.1.2.2.1.10" => [new SnmpVarBind("1.3.6.1.2.1.2.2.1.10.1", "Counter32", "1000")],
                _ => []
            }
        };

        await Create(db, client).PollAsync(device.Id, CancellationToken.None);

        var saved = await db.Devices.Include(d => d.Interfaces).SingleAsync();
        Assert.True(saved.IsUp);
        Assert.NotNull(saved.LastSeen);
        Assert.Equal(1, saved.Interfaces.Single().IfOperStatus);
        Assert.Contains(db.SnmpMetrics, m => m.Name == "sysUpTime" && m.NumericValue == 123456);
        Assert.Contains(db.SnmpMetrics, m => m.Name == "ifInOctets" && m.InterfaceId == saved.Interfaces.Single().Id);
    }

    [Fact]
    public async Task SnmpHatasi_CihazDownOlur()
    {
        var db = TestHelpers.NewDb();
        var device = TestHelpers.NewDevice();
        device.IsUp = true;
        db.Devices.Add(device);
        await db.SaveChangesAsync();

        var client = new FakeSnmpClient { Failure = new SnmpException("zaman aşımı") };
        await Create(db, client).PollAsync(device.Id, CancellationToken.None);

        Assert.False((await db.Devices.SingleAsync()).IsUp);
    }

    [Fact]
    public async Task KuralOidleri_MetrikOlarakKaydedilir()
    {
        var db = TestHelpers.NewDb();
        var device = TestHelpers.NewDevice();
        db.Devices.Add(device);
        db.AlertRules.Add(new AlertRule
        {
            Name = "r", Type = NetMon.Core.Enums.AlertRuleType.MetricThreshold, Oid = "1.3.6.1.4.1.9.2.1.57.0", MetricName = "cpu",
            Operator = NetMon.Core.Enums.ComparisonOperator.GreaterThan, Threshold = 90, IsEnabled = true, CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var client = new FakeSnmpClient
        {
            OnGet = oids => oids.Contains("1.3.6.1.4.1.9.2.1.57.0")
                ? [new SnmpVarBind("1.3.6.1.4.1.9.2.1.57.0", "Integer32", "97")]
                : [new SnmpVarBind("1.3.6.1.2.1.1.3.0", "TimeTicks", "1")]
        };
        await Create(db, client).PollAsync(device.Id, CancellationToken.None);

        Assert.Contains(db.SnmpMetrics, m => m.Name == "cpu" && m.NumericValue == 97);
    }
}
