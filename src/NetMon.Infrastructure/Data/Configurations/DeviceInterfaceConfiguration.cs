using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetMon.Core.Entities;

namespace NetMon.Infrastructure.Data.Configurations;

public class DeviceInterfaceConfiguration : IEntityTypeConfiguration<DeviceInterface>
{
    public void Configure(EntityTypeBuilder<DeviceInterface> builder)
    {
        builder.ToTable("device_interfaces");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.IfDescr).IsRequired().HasMaxLength(255);

        // Bir cihazda aynı IfIndex iki kez bulunamaz
        builder.HasIndex(i => new { i.DeviceId, i.IfIndex }).IsUnique();
    }
}
