using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class FixedItemConfiguration : IEntityTypeConfiguration<FixedItem>
{
    public void Configure(EntityTypeBuilder<FixedItem> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(FixedItem.MaxNameLength);
        builder.Property(x => x.Unit).HasMaxLength(FixedItem.MaxUnitLength);
        builder.HasIndex(x => x.Week);
    }
}
