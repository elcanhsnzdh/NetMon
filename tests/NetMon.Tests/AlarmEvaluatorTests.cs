using Microsoft.Extensions.Logging.Abstractions;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Core.Options;
using NetMon.Infrastructure.Services;

namespace NetMon.Tests;

public class AlarmEvaluatorTests
{
    [Theory]
    [InlineData(ComparisonOperator.GreaterThan, 5, 4, true)]
    [InlineData(ComparisonOperator.GreaterThan, 4, 4, false)]
    [InlineData(ComparisonOperator.GreaterOrEqual, 4, 4, true)]
    [InlineData(ComparisonOperator.LessThan, 3, 4, true)]
    [InlineData(ComparisonOperator.LessOrEqual, 4, 4, true)]
    [InlineData(ComparisonOperator.Equal, 4, 4, true)]
    [InlineData(ComparisonOperator.NotEqual, 4, 4, false)]
    [InlineData(ComparisonOperator.NotEqual, 5, 4, true)]
    public void Compare_OperatorlariDogruCalisir(ComparisonOperator op, double value, double threshold, bool expected) =>
        Assert.Equal(expected, AlarmEvaluator.Compare(value, op, threshold));

    private static AlarmEvaluator Create(Infrastructure_Db db) =>
        new(db.Context, TestHelpers.Opts(new AlarmOptions { DedupMinutes = 15 }), NullLogger<AlarmEvaluator>.Instance);

    // Küçük sarmalayıcı: aynı bağlamı paylaşmak için
    private sealed record Infrastructure_Db(NetMon.Infrastructure.Data.NetMonDbContext Context);

    private static async Task<(Infrastructure_Db Db, Device Device)> SetupAsync()
    {
        var db = new Infrastructure_Db(TestHelpers.NewDb());
        var device = TestHelpers.NewDevice();
        db.Context.Devices.Add(device);
        await db.Context.SaveChangesAsync();
        return (db, device);
    }

    [Fact]
    public async Task MetrikEsigiAsilinca_AlarmUretilir_VeTekrarlanmaz()
    {
        var (db, device) = await SetupAsync();
        db.Context.AlertRules.Add(new AlertRule
        {
            Name = "CPU yüksek", Type = AlertRuleType.MetricThreshold, Oid = "1.3.6.1.4.1.1.1", MetricName = "cpu",
            Operator = ComparisonOperator.GreaterThan, Threshold = 80, IsEnabled = true, CreatedAt = DateTime.UtcNow
        });
        db.Context.SnmpMetrics.Add(new SnmpMetric
        {
            DeviceId = device.Id, Oid = "1.3.6.1.4.1.1.1", Name = "cpu", Value = "95", NumericValue = 95, Timestamp = DateTime.UtcNow
        });
        await db.Context.SaveChangesAsync();

        var evaluator = Create(db);
        Assert.Equal(1, await evaluator.EvaluateMetricRulesAsync(CancellationToken.None));
        Assert.Equal(0, await evaluator.EvaluateMetricRulesAsync(CancellationToken.None)); // tekrar önleme
        Assert.Single(db.Context.Alerts);
    }

    [Fact]
    public async Task EsikAsilmadiysa_AlarmUretilmez()
    {
        var (db, device) = await SetupAsync();
        db.Context.AlertRules.Add(new AlertRule
        {
            Name = "CPU", Type = AlertRuleType.MetricThreshold, Oid = "1.2.3", Operator = ComparisonOperator.GreaterThan,
            Threshold = 80, IsEnabled = true, CreatedAt = DateTime.UtcNow
        });
        db.Context.SnmpMetrics.Add(new SnmpMetric
        {
            DeviceId = device.Id, Oid = "1.2.3", Name = "x", Value = "10", NumericValue = 10, Timestamp = DateTime.UtcNow
        });
        await db.Context.SaveChangesAsync();

        Assert.Equal(0, await Create(db).EvaluateMetricRulesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task PasifKural_Degerlendirilmez()
    {
        var (db, device) = await SetupAsync();
        db.Context.AlertRules.Add(new AlertRule
        {
            Name = "Pasif", Type = AlertRuleType.MetricThreshold, Oid = "1.2.3", Operator = ComparisonOperator.GreaterThan,
            Threshold = 1, IsEnabled = false, CreatedAt = DateTime.UtcNow
        });
        db.Context.SnmpMetrics.Add(new SnmpMetric
        {
            DeviceId = device.Id, Oid = "1.2.3", Name = "x", Value = "10", NumericValue = 10, Timestamp = DateTime.UtcNow
        });
        await db.Context.SaveChangesAsync();

        Assert.Equal(0, await Create(db).EvaluateMetricRulesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task SyslogAnahtarKelime_EslesirseAlarmUretir_SeviyeFiltresiUygulanir()
    {
        var (db, device) = await SetupAsync();
        db.Context.AlertRules.Add(new AlertRule
        {
            Name = "Link down", Type = AlertRuleType.SyslogKeyword, Keyword = "link down", MinSeverity = 4,
            IsEnabled = true, CreatedAt = DateTime.UtcNow
        });
        db.Context.SyslogMessages.AddRange(
            new SyslogMessage { Host = "r1", DeviceId = device.Id, Severity = 3, Message = "Interface Gi0/1 LINK DOWN", RawMessage = "x", Timestamp = DateTime.UtcNow },
            new SyslogMessage { Host = "r1", DeviceId = device.Id, Severity = 6, Message = "link down (info)", RawMessage = "x", Timestamp = DateTime.UtcNow },
            new SyslogMessage { Host = "r1", DeviceId = device.Id, Severity = 3, Message = "başka bir şey", RawMessage = "x", Timestamp = DateTime.UtcNow });
        await db.Context.SaveChangesAsync();

        var (created, lastId) = await Create(db).EvaluateSyslogRulesAsync(0, CancellationToken.None);

        Assert.Equal(1, created);
        Assert.Equal(db.Context.SyslogMessages.Max(s => s.Id), lastId);
    }

    [Fact]
    public async Task CihazsizSyslog_AlarmUretmez_AmaImlecIlerler()
    {
        var (db, _) = await SetupAsync();
        db.Context.AlertRules.Add(new AlertRule
        {
            Name = "k", Type = AlertRuleType.SyslogKeyword, Keyword = "x", IsEnabled = true, CreatedAt = DateTime.UtcNow
        });
        db.Context.SyslogMessages.Add(new SyslogMessage { Host = "bilinmiyor", Severity = 3, Message = "x", RawMessage = "x", Timestamp = DateTime.UtcNow });
        await db.Context.SaveChangesAsync();

        var (created, lastId) = await Create(db).EvaluateSyslogRulesAsync(0, CancellationToken.None);
        Assert.Equal(0, created);
        Assert.True(lastId > 0);
    }
}
