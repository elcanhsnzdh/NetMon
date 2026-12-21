using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NetMon.Core.Entities;
using NetMon.Core.Interfaces;

namespace NetMon.Infrastructure.Data;

/// <summary>Uygulamanın EF Core veritabanı bağlamı. Cihazın gizli alanları şifreli saklanır.</summary>
public class NetMonDbContext(DbContextOptions<NetMonDbContext> options, ISecretProtector? protector = null) : DbContext(options)
{
    /// <summary>Gizli alanları şifreleyen bileşen (yoksa dönüştürücü uygulanmaz, ör. yalnızca ham veri okuyan araçlar).</summary>
    public ISecretProtector? Protector { get; } = protector;

    public DbSet<Device> Devices => Set<Device>();
    public DbSet<DeviceInterface> DeviceInterfaces => Set<DeviceInterface>();
    public DbSet<SnmpMetric> SnmpMetrics => Set<SnmpMetric>();
    public DbSet<SyslogMessage> SyslogMessages => Set<SyslogMessage>();
    public DbSet<AlertRule> AlertRules => Set<AlertRule>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configurations klasöründeki tüm IEntityTypeConfiguration sınıflarını uygular
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NetMonDbContext).Assembly);

        if (Protector is null) return;
        var converter = new ValueConverter<string?, string?>(
            v => v == null ? null : Protector.Protect(v),
            v => v == null ? null : Protector.Unprotect(v));

        modelBuilder.Entity<Device>(b =>
        {
            b.Property(d => d.SnmpCommunity).HasConversion(converter);
            b.Property(d => d.SnmpWriteCommunity).HasConversion(converter);
            b.Property(d => d.AuthPassword).HasConversion(converter);
            b.Property(d => d.PrivPassword).HasConversion(converter);
        });
    }
}
