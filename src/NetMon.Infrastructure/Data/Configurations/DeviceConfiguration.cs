using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetMon.Core.Entities;

namespace NetMon.Infrastructure.Data.Configurations;

public class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Name).IsRequired().HasMaxLength(100);
        builder.Property(d => d.IpAddress).IsRequired().HasMaxLength(45); // IPv6 dahil
        builder.Property(d => d.SnmpVersion).HasConversion<string>().HasMaxLength(10);
        // Gizli alanlar şifreli saklanır; şifreli değer düz metinden uzun olduğundan sütun geniştir (düz metin sınırı DTO'da)
        builder.Property(d => d.SnmpCommunity).HasMaxLength(1000);
        builder.Property(d => d.SnmpWriteCommunity).HasMaxLength(1000);
        builder.Property(d => d.SnmpV3Username).HasMaxLength(100);
        builder.Property(d => d.AuthProtocol).HasConversion<string>().HasMaxLength(10);
        builder.Property(d => d.AuthPassword).HasMaxLength(1000);
        builder.Property(d => d.PrivProtocol).HasConversion<string>().HasMaxLength(10);
        builder.Property(d => d.PrivPassword).HasMaxLength(1000);
        builder.Property(d => d.LastSeen).HasColumnType("timestamptz");

        builder.HasIndex(d => d.IpAddress).IsUnique();

        // Cihaz silinince arayüzler ve metrikler de silinir
        builder.HasMany(d => d.Interfaces).WithOne(i => i.Device)
            .HasForeignKey(i => i.DeviceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(d => d.Metrics).WithOne(m => m.Device)
            .HasForeignKey(m => m.DeviceId).OnDelete(DeleteBehavior.Cascade);
    }
}
