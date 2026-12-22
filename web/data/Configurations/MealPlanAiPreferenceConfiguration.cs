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

        // All three sources are on until the family chooses, also in the row saved before there was a choice. The sentinel is true
        // (the CLR default of the model), so EF always writes false and leaves true to the default.
        builder.Property(x => x.UseMambeno).HasDefaultValue(true).HasSentinel(true);
        builder.Property(x => x.UseRecipeBook).HasDefaultValue(true).HasSentinel(true);
        builder.Property(x => x.UseOwnDishes).HasDefaultValue(true).HasSentinel(true);
    }
}
