using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetMon.Core.Entities;

namespace NetMon.Infrastructure.Data.Configurations;

public class SnmpMetricConfiguration : IEntityTypeConfiguration<SnmpMetric>
{
    public void Configure(EntityTypeBuilder<SnmpMetric> builder)
    {
        builder.ToTable("snmp_metrics");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Oid).IsRequired().HasMaxLength(255);
        builder.Property(m => m.Name).IsRequired().HasMaxLength(150);
        builder.Property(m => m.Value).IsRequired().HasMaxLength(1000);
        builder.Property(m => m.Timestamp).HasColumnType("timestamptz");

        builder.HasIndex(m => new { m.DeviceId, m.Timestamp });

        // Arayüz silinince ona bağlı metrikler de silinir
        builder.HasOne(m => m.Interface).WithMany()
            .HasForeignKey(m => m.InterfaceId).OnDelete(DeleteBehavior.Cascade);
    }
}
