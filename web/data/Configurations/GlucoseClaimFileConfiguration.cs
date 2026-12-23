using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class GlucoseClaimFileConfiguration : IEntityTypeConfiguration<GlucoseClaimFile>
{
    public void Configure(EntityTypeBuilder<GlucoseClaimFile> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.OriginalFileName).HasMaxLength(GlucoseClaimFile.MaxFileNameLength);
        builder.Property(x => x.RelativePath).HasMaxLength(GlucoseClaimFile.MaxRelativePathLength);
        builder.Property(x => x.ContentType).HasMaxLength(GlucoseClaimFile.MaxContentTypeLength);
        builder.HasIndex(x => x.ClaimId);
        builder.HasIndex(x => x.RelativePath).IsUnique();
    }
}
