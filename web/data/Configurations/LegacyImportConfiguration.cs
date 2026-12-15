using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class LegacyImportConfiguration : IEntityTypeConfiguration<LegacyImport>
{
    public void Configure(EntityTypeBuilder<LegacyImport> builder)
    {
        builder.Property(x => x.Source).HasMaxLength(200);
        builder.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Summary).HasMaxLength(500);
        builder.HasIndex(x => x.Source).IsUnique();
    }
}
