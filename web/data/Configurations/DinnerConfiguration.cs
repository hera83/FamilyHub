using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class DinnerConfiguration : IEntityTypeConfiguration<Dinner>
{
    public void Configure(EntityTypeBuilder<Dinner> builder)
    {
        builder.Property(x => x.Course).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Title).HasMaxLength(Dinner.MaxTitleLength);
        builder.Property(x => x.MambenoRecipe).HasMaxLength(Dinner.MaxMambenoRecipeLength);
        builder.Property(x => x.Items).HasMaxLength(Dinner.MaxItemsLength);
        builder.HasIndex(x => new { x.Date, x.Course }).IsUnique();
    }
}
