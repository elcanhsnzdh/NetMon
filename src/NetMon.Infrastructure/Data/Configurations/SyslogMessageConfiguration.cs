using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetMon.Core.Entities;

namespace NetMon.Infrastructure.Data.Configurations;

public class SyslogMessageConfiguration : IEntityTypeConfiguration<SyslogMessage>
{
    public void Configure(EntityTypeBuilder<SyslogMessage> builder)
    {
        builder.ToTable("syslog_messages");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Host).IsRequired().HasMaxLength(255);
        builder.Property(s => s.Message).IsRequired().HasMaxLength(4000);
        builder.Property(s => s.RawMessage).IsRequired().HasMaxLength(8000);
        builder.Property(s => s.Timestamp).HasColumnType("timestamptz");

        builder.HasIndex(s => s.Timestamp);
        builder.HasIndex(s => s.Host);

        // Cihaz silinince syslog kayıtları korunur, DeviceId boşalır
        builder.HasOne(s => s.Device).WithMany()
            .HasForeignKey(s => s.DeviceId).OnDelete(DeleteBehavior.SetNull);
    }
}
