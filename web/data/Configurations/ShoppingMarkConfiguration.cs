using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class ShoppingMarkConfiguration : IEntityTypeConfiguration<ShoppingMark>
{
    public void Configure(EntityTypeBuilder<ShoppingMark> builder)
    {
        builder.Property(x => x.Key).HasMaxLength(GroceryRule.MaxKeyLength);
        builder.Property(x => x.Marks).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.Week, x.Key }).IsUnique();
    }
}
