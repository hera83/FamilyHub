using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class GroceryRuleConfiguration : IEntityTypeConfiguration<GroceryRule>
{
    public void Configure(EntityTypeBuilder<GroceryRule> builder)
    {
        builder.Property(x => x.Key).HasMaxLength(GroceryRule.MaxKeyLength);
        builder.Property(x => x.Mode).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.PackMeasure).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.PackSizes).HasMaxLength(GroceryRule.MaxPackSizesLength);
        builder.Property(x => x.Section).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => x.Key).IsUnique();
    }
}
