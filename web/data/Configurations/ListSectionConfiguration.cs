using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class ListSectionConfiguration : IEntityTypeConfiguration<ListSection>
{
    public void Configure(EntityTypeBuilder<ListSection> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(ListSection.MaxNameLength);
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.ListId, x.Position });
        builder.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Cascade);
    }
}
