using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NetMon.Core.Dtos;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Core.Exceptions;
using NetMon.Core.Options;
using NetMon.Infrastructure.Services;
using NetMon.Infrastructure.Snmp;

namespace NetMon.Tests;

public class ServiceTests
{
    [Fact]
    public async Task Cihaz_AyniIpIkinciKezEklenemez()
    {
        var db = TestHelpers.NewDb();
        var svc = new DeviceService(db);
        await svc.CreateAsync(new DeviceSaveDto { Name = "A", IpAddress = "10.1.1.1" }, 1, default);

        await Assert.ThrowsAsync<ConflictException>(() =>
            svc.CreateAsync(new DeviceSaveDto { Name = "B", IpAddress = "10.1.1.1" }, 1, default));
    }

    [Fact]
    public async Task Cihaz_DtoGizliDegerSizdirmaz_DuzenlemedeBosCommunityKorunur()
    {
        var db = TestHelpers.NewDb();
        var svc = new DeviceService(db);
        var created = await svc.CreateAsync(new DeviceSaveDto
        {
            Name = "A", IpAddress = "10.1.1.2", SnmpCommunity = "gizli", SnmpWriteCommunity = "yaz"
        }, 1, default);

        Assert.True(created.HasCommunity);
        Assert.DoesNotContain("gizli", System.Text.Json.JsonSerializer.Serialize(created));

        await svc.UpdateAsync(created.Id, new DeviceSaveDto { Name = "A2", IpAddress = "10.1.1.2" }, 1, default);
        var entity = await db.Devices.SingleAsync();
        Assert.Equal("A2", entity.Name);
        Assert.Equal("gizli", entity.SnmpCommunity);
        Assert.Equal("yaz", entity.SnmpWriteCommunity);
    }

    [Fact]
    public async Task Cihaz_V3KullaniciAdisizReddedilir()
    {
        var svc = new DeviceService(TestHelpers.NewDb());
        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            svc.CreateAsync(new DeviceSaveDto { Name = "A", IpAddress = "1.1.1.1", SnmpVersion = SnmpVersion.V3 }, 1, default));
    }

    [Fact]
    public async Task Cihaz_YazmaIslemleriDenetimKaydiOlusturur()
    {
        var db = TestHelpers.NewDb();
        db.Users.Add(new User { Username = "a", PasswordHash = "x", Role = UserRole.Admin });
        await db.SaveChangesAsync();
        var svc = new DeviceService(db);
        var d = await svc.CreateAsync(new DeviceSaveDto { Name = "A", IpAddress = "10.1.1.3" }, 1, default);
        await svc.DeleteAsync(d.Id, 1, default);

        Assert.Equal(["DeviceCreate", "DeviceDelete"], db.AuditLogs.OrderBy(a => a.Id).Select(a => a.Action).ToArray());
    }

    [Fact]
    public async Task SnmpSet_IstemciyeIletilir_VeDenetimeYazilir()
    {
        var db = TestHelpers.NewDb();
        db.Users.Add(new User { Username = "a", PasswordHash = "x", Role = UserRole.Admin });
        var device = TestHelpers.NewDevice();
        device.SnmpWriteCommunity = "private";
        db.Devices.Add(device);
        await db.SaveChangesAsync();

        var client = new FakeSnmpClient();
        var svc = new SnmpManagementService(db, new FakeClientFactory(client), null!, TestHelpers.Opts(new SnmpOptions()),
            NullLogger<SnmpManagementService>.Instance);

        var ok = await svc.SetAsync(device.Id, new SnmpSetRequestDto { Oid = "1.3.6.1.2.1.1.5.0", Type = "OctetString", Value = "yeni" }, 1, default);

        Assert.True(ok);
        Assert.Equal("yeni", Assert.Single(client.SetCalls).Value);
        Assert.Contains(db.AuditLogs, a => a.Action == "SnmpSet");
        Assert.DoesNotContain(db.AuditLogs, a => a.Target.Contains("yeni")); // değer denetim kaydına yazılmaz
    }

    [Fact]
    public async Task ArayuzKesfi_IfTableiKaydeder()
    {
        var db = TestHelpers.NewDb();
        db.Users.Add(new User { Username = "a", PasswordHash = "x", Role = UserRole.Admin });
        var device = TestHelpers.NewDevice();
        db.Devices.Add(device);
        await db.SaveChangesAsync();

        var client = new FakeSnmpClient
        {
            OnWalk = oid => oid switch
            {
                "1.3.6.1.2.1.2.2.1.2" => [new("1.3.6.1.2.1.2.2.1.2.1", "OctetString", "Gi0/1"), new("1.3.6.1.2.1.2.2.1.2.2", "OctetString", "Gi0/2")],
                "1.3.6.1.2.1.2.2.1.5" => [new("1.3.6.1.2.1.2.2.1.5.1", "Gauge32", "1000000000")],
                "1.3.6.1.2.1.2.2.1.7" => [new("1.3.6.1.2.1.2.2.1.7.1", "Integer32", "1")],
                "1.3.6.1.2.1.2.2.1.8" => [new("1.3.6.1.2.1.2.2.1.8.1", "Integer32", "2")],
                _ => []
            }
        };
        var svc = new SnmpManagementService(db, new FakeClientFactory(client), null!, TestHelpers.Opts(new SnmpOptions()),
            NullLogger<SnmpManagementService>.Instance);

        var result = await svc.DiscoverInterfacesAsync(device.Id, 1, default);
        var again = await svc.DiscoverInterfacesAsync(device.Id, 1, default); // tekrar çalıştırmak kopya üretmemeli

        Assert.Equal(2, result!.Count);
        Assert.Equal(2, again!.Count);
        Assert.Equal(1_000_000_000, result[0].IfSpeed);
        Assert.Equal(2, result[0].IfOperStatus);
    }

    [Fact]
    public void SnmpV3_DesteklenmedigiIcinHataVerir()
    {
        var factory = new SnmpClientFactory([new SharpSnmpClient(TestHelpers.Opts(new SnmpOptions()), NullLogger<SharpSnmpClient>.Instance)]);
        Assert.NotNull(factory.GetClient(SnmpVersion.V2c));
        Assert.Throws<SnmpException>(() => factory.GetClient(SnmpVersion.V3));
    }

    [Fact]
    public async Task Auth_DogruParolaTokenDoner_YanlisParolaNull()
    {
        var db = TestHelpers.NewDb();
        var hasher = new PasswordHasher<User>();
        var user = new User { Username = "admin", Role = UserRole.Admin };
        user.PasswordHash = hasher.HashPassword(user, "Sifre123!");
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var auth = new AuthService(db, hasher,
            TestHelpers.Opts(new JwtOptions { Key = new string('k', 40), ExpireMinutes = 5 }), NullLogger<AuthService>.Instance);

        var ok = await auth.LoginAsync(new LoginRequestDto { Username = "admin", Password = "Sifre123!" }, default);
        Assert.NotNull(ok);
        Assert.Equal(UserRole.Admin, ok!.Role);
        Assert.Equal(3, ok.Token.Split('.').Length);

        Assert.Null(await auth.LoginAsync(new LoginRequestDto { Username = "admin", Password = "yanlis" }, default));
        Assert.Null(await auth.LoginAsync(new LoginRequestDto { Username = "yok", Password = "x" }, default));

        user.IsActive = false;
        await db.SaveChangesAsync();
        Assert.Null(await auth.LoginAsync(new LoginRequestDto { Username = "admin", Password = "Sifre123!" }, default));
    }

    [Fact]
    public async Task Kullanici_SonAktifAdminPasiflestirilemez()
    {
        var db = TestHelpers.NewDb();
        var svc = new UserService(db, new PasswordHasher<User>());
        var admin = await svc.CreateAsync(new UserCreateDto { Username = "admin1", Password = "12345678", Role = UserRole.Admin }, 1, default);

        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            svc.UpdateAsync(admin.Id, new UserUpdateDto { Role = UserRole.Viewer, IsActive = true }, admin.Id, default));

        var second = await svc.CreateAsync(new UserCreateDto { Username = "admin2", Password = "12345678", Role = UserRole.Admin }, admin.Id, default);
        var updated = await svc.UpdateAsync(second.Id, new UserUpdateDto { Role = UserRole.Viewer, IsActive = true }, admin.Id, default);
        Assert.Equal(UserRole.Viewer, updated!.Role);
    }

    [Fact]
    public void SayacHizi_ArtisVeSifirlanmaDogruHesaplanir()
    {
        var t0 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var points = MetricService.ToRates(
        [
            (t0, 1000), (t0.AddSeconds(10), 2000), (t0.AddSeconds(20), 100), (t0.AddSeconds(30), 600)
        ]);

        Assert.Equal(2, points.Count); // sıfırlanma atlandı
        Assert.Equal(100, points[0].Value);
        Assert.Equal(50, points[1].Value);
    }

    [Fact]
    public async Task Syslog_CihazIpIleEslesir()
    {
        var db = TestHelpers.NewDb();
        var device = TestHelpers.NewDevice("192.168.1.10");
        db.Devices.Add(device);
        await db.SaveChangesAsync();
        var svc = new SyslogService(db);

        await svc.IngestAsync("192.168.1.10", "<27>Oct 11 22:14:15 sw1 %LINK-3-UPDOWN: Interface down", default);
        await svc.IngestAsync("203.0.113.5", "<13>baska", default);

        var list = await db.SyslogMessages.OrderBy(s => s.Id).ToListAsync();
        Assert.Equal(device.Id, list[0].DeviceId);
        Assert.Equal(3, list[0].Severity);
        Assert.Null(list[1].DeviceId);
    }
}
