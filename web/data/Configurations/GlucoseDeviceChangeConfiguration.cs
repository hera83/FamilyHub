using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class GlucoseDeviceChangeConfiguration : IEntityTypeConfiguration<GlucoseDeviceChange>
{
    public void Configure(EntityTypeBuilder<GlucoseDeviceChange> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Reference).HasMaxLength(GlucoseDeviceChange.MaxReferenceLength);
        builder.HasIndex(x => new { x.MemberId, x.Kind, x.ChangedAt });
    }
}
