using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;

namespace NetMon.Infrastructure.Data;

/// <summary>Hiç kullanıcı yoksa yapılandırmadaki bilgilerle ilk Admin hesabını oluşturur.</summary>
public class DatabaseSeeder(
    IServiceScopeFactory scopeFactory,
    ISecretProtector protector,
    IOptions<SeedOptions> options,
    ILogger<DatabaseSeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        await EncryptLegacySecretsAsync(ct);

        var seed = options.Value;
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NetMonDbContext>();
            if (await db.Users.AnyAsync(ct)) return;

            if (string.IsNullOrWhiteSpace(seed.AdminPassword))
            {
                logger.LogWarning("Kullanıcı yok ve Seed:AdminPassword ayarlanmamış; ilk yönetici oluşturulmadı.");
                return;
            }

            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            var admin = new User { Username = seed.AdminUsername, Role = UserRole.Admin, CreatedAt = DateTime.UtcNow };
            admin.PasswordHash = hasher.HashPassword(admin, seed.AdminPassword);
            db.Users.Add(admin);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("İlk yönetici hesabı oluşturuldu: {Username}", admin.Username);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Veritabanı henüz hazır değilse (migration uygulanmamış vb.) uygulama başlatmayı engelleme
            logger.LogError(ex, "Veritabanı tohumlanamadı; migration uygulandığından emin olun.");
        }
    }

    /// <summary>
    /// Şifrelenmemiş (eski) veya eski anahtarla şifrelenmiş cihaz sırlarını güncel anahtarla yeniden yazar.
    /// Şema değişmediği için migration gerekmez; işlem idempotenttir.
    /// </summary>
    private async Task EncryptLegacySecretsAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NetMonDbContext>();
            if (!db.Database.IsNpgsql()) return; // ham SQL yalnızca PostgreSQL için

            var pattern = protector.CurrentPrefix + "%";
            var ids = await db.Database.SqlQuery<int>($"""
                SELECT "Id" AS "Value" FROM devices WHERE
                    ("SnmpCommunity" IS NOT NULL AND "SnmpCommunity" NOT LIKE {pattern})
                 OR ("SnmpWriteCommunity" IS NOT NULL AND "SnmpWriteCommunity" NOT LIKE {pattern})
                 OR ("AuthPassword" IS NOT NULL AND "AuthPassword" NOT LIKE {pattern})
                 OR ("PrivPassword" IS NOT NULL AND "PrivPassword" NOT LIKE {pattern})
                """).ToListAsync(ct);
            if (ids.Count == 0) return;

            var devices = await db.Devices.Where(d => ids.Contains(d.Id)).ToListAsync(ct);
            foreach (var d in devices)
            {
                // Değer dönüştürücü okurken çözdü; değişmemiş görünse de yazılmasını zorla
                foreach (var name in new[] { nameof(Device.SnmpCommunity), nameof(Device.SnmpWriteCommunity), nameof(Device.AuthPassword), nameof(Device.PrivPassword) })
                {
                    var prop = db.Entry(d).Property(name);
                    if (prop.CurrentValue is not null) prop.IsModified = true;
                }
            }
            await db.SaveChangesAsync(ct);
            logger.LogInformation("{Count} cihazın gizli alanları güncel anahtarla şifrelendi.", devices.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Mevcut cihaz sırları şifrelenemedi; migration ve Encryption:Key ayarını kontrol edin.");
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
