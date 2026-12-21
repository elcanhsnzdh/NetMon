using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetMon.Core.Entities;

namespace NetMon.Infrastructure.Data.Configurations;

public class AlertRuleConfiguration : IEntityTypeConfiguration<AlertRule>
{
    public void Configure(EntityTypeBuilder<AlertRule> builder)
    {
        builder.ToTable("alert_rules");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name).IsRequired().HasMaxLength(150);
        builder.Property(r => r.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(r => r.MetricName).HasMaxLength(150);
        builder.Property(r => r.Oid).HasMaxLength(255);
        builder.Property(r => r.Operator).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Keyword).HasMaxLength(200);
        builder.Property(r => r.CreatedAt).HasColumnType("timestamptz");

        // Cihaz silinince o cihaza özel kurallar da silinir
        builder.HasOne(r => r.Device).WithMany()
            .HasForeignKey(r => r.DeviceId).OnDelete(DeleteBehavior.Cascade);
    }
}
