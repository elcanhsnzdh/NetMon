using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NetMon.Core.Dtos;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Infrastructure.Data;

namespace NetMon.Tests;

/// <summary>API'nin kimlik doğrulama / rol yetkilendirme davranışını gerçek HTTP hattı üzerinden sınar (bellek içi DB).</summary>
public class ApiIntegrationTests : IClassFixture<ApiIntegrationTests.Factory>
{
    public class Factory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = Guid.NewGuid().ToString();

        public Factory()
        {
            // Program.cs bu değeri başlangıçta okur; ortam değişkeni user-secrets'tan önceliklidir
            Environment.SetEnvironmentVariable("Jwt__Key", new string('t', 48));
            Environment.SetEnvironmentVariable("Encryption__Key", TestHelpers.TestEncryptionKey);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IHostedService>(); // polling/syslog/alarm servisleri testte çalışmasın
                services.RemoveAll<DbContextOptions<NetMonDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<NetMonDbContext>>();
                services.AddDbContext<NetMonDbContext>(o => o.UseInMemoryDatabase(_dbName));

                using var scope = services.BuildServiceProvider().CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<NetMonDbContext>();
                var hasher = new PasswordHasher<User>();
                foreach (var (name, role) in new[] { ("admin", UserRole.Admin), ("viewer", UserRole.Viewer) })
                {
                    var u = new User { Username = name, Role = role, CreatedAt = DateTime.UtcNow };
                    u.PasswordHash = hasher.HashPassword(u, "Parola123!");
                    db.Users.Add(u);
                }
                db.SaveChanges();
            });
        }
    }

    private readonly Factory _factory;
    public ApiIntegrationTests(Factory factory) => _factory = factory;

    private async Task<HttpClient> ClientAsync(string? user)
    {
        var client = _factory.CreateClient();
        if (user is null) return client;
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto { Username = user, Password = "Parola123!" });
        resp.EnsureSuccessStatusCode();
        var login = (await resp.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOpts))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return client;
    }

    private static readonly System.Text.Json.JsonSerializerOptions JsonOpts = new(System.Text.Json.JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Anonim_KorunanUclaraErisemez()
    {
        var client = await ClientAsync(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/devices")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/dashboard")).StatusCode);
    }

    [Fact]
    public async Task YanlisParola_401_ProblemDetails()
    {
        var client = await ClientAsync(null);
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto { Username = "admin", Password = "yanlis" });
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        Assert.Contains("problem+json", resp.Content.Headers.ContentType!.ToString());
    }

    [Fact]
    public async Task Viewer_Okuyabilir_AmaYazamaz()
    {
        var client = await ClientAsync("viewer");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/devices")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/alerts")).StatusCode);

        var create = await client.PostAsJsonAsync("/api/v1/devices", new DeviceSaveDto { Name = "x", IpAddress = "10.9.9.9" });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/v1/devices/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync("/api/v1/devices/1/snmp/set", new SnmpSetRequestDto { Oid = "1.3.6.1.2.1.1.5.0", Value = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync("/api/v1/alert-rules", new AlertRuleSaveDto { Name = "r", Keyword = "k", Type = AlertRuleType.SyslogKeyword })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/dashboard/audit")).StatusCode);
    }

    [Fact]
    public async Task Admin_CihazEkleyipListeler_GizliDegerlerDonmez()
    {
        var client = await ClientAsync("admin");
        var create = await client.PostAsJsonAsync("/api/v1/devices",
            new DeviceSaveDto { Name = "Çekirdek", IpAddress = "10.20.30.40", SnmpCommunity = "cok-gizli" }, JsonOpts);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var json = await client.GetStringAsync("/api/v1/devices");
        Assert.Contains("10.20.30.40", json);
        Assert.DoesNotContain("cok-gizli", json);

        var dup = await client.PostAsJsonAsync("/api/v1/devices", new DeviceSaveDto { Name = "Kopya", IpAddress = "10.20.30.40" }, JsonOpts);
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
    }

    [Fact]
    public async Task Dogrulama_HataliGirdi400Doner()
    {
        var client = await ClientAsync("admin");
        var resp = await client.PostAsJsonAsync("/api/v1/devices", new { name = "", ipAddress = "" });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Admin_DenetimKayitlariniGorur()
    {
        var client = await ClientAsync("admin");
        await client.PostAsJsonAsync("/api/v1/devices", new DeviceSaveDto { Name = "A", IpAddress = "10.77.0.1" }, JsonOpts);
        var audit = await client.GetFromJsonAsync<List<AuditLogDto>>("/api/v1/dashboard/audit", JsonOpts);
        Assert.Contains(audit!, a => a.Action == "DeviceCreate");
    }

    [Fact]
    public async Task SnmpErisilemeyenCihaz_502Doner()
    {
        var client = await ClientAsync("admin");
        var created = await (await client.PostAsJsonAsync("/api/v1/devices",
            new DeviceSaveDto { Name = "Ölü", IpAddress = "127.0.0.1", SnmpCommunity = "public" }, JsonOpts))
            .Content.ReadFromJsonAsync<DeviceDto>(JsonOpts);
        var resp = await client.PostAsJsonAsync($"/api/v1/devices/{created!.Id}/snmp/get", new SnmpOidRequestDto { Oid = "1.3.6.1.2.1.1.1.0" });
        Assert.Equal(HttpStatusCode.BadGateway, resp.StatusCode);
    }
}
