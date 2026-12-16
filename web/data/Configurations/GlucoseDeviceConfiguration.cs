using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class GlucoseDeviceConfiguration : IEntityTypeConfiguration<GlucoseDevice>
{
    public void Configure(EntityTypeBuilder<GlucoseDevice> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.MemberId, x.Kind }).IsUnique();
    }
}
