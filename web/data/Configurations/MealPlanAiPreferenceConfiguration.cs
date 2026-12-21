using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class MealPlanAiPreferenceConfiguration : IEntityTypeConfiguration<MealPlanAiPreference>
{
    public void Configure(EntityTypeBuilder<MealPlanAiPreference> builder)
    {
        // MealPlanAiManager keeps ReuseCount within MealPlanAiRules.MinReuse–MaxReuse and trims the wish before it is saved.
        builder.Property(x => x.Wish).HasMaxLength(MealPlanAiPreference.MaxWishLength);
    }
}
