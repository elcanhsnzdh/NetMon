using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetMon.Core.Entities;

namespace NetMon.Infrastructure.Data.Configurations;

public class AlertConfiguration : IEntityTypeConfiguration<Alert>
{
    public void Configure(EntityTypeBuilder<Alert> builder)
    {
        builder.ToTable("alerts");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Message).IsRequired().HasMaxLength(1000);
        builder.Property(a => a.CreatedAt).HasColumnType("timestamptz");
        builder.Property(a => a.AcknowledgedAt).HasColumnType("timestamptz");

        builder.HasIndex(a => a.CreatedAt);

        builder.HasOne(a => a.AlertRule).WithMany()
            .HasForeignKey(a => a.AlertRuleId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(a => a.Device).WithMany()
            .HasForeignKey(a => a.DeviceId).OnDelete(DeleteBehavior.Cascade);

        // Onaylayan kullanıcı silinirse alarm kaydı korunur
        builder.HasOne(a => a.AcknowledgedByUser).WithMany()
            .HasForeignKey(a => a.AcknowledgedByUserId).OnDelete(DeleteBehavior.SetNull);
    }
}
