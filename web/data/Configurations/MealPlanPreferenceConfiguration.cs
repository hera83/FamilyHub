using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using web.Data.Models;

namespace web.Data.Configurations;

public class MealPlanPreferenceConfiguration : IEntityTypeConfiguration<MealPlanPreference>
{
    public void Configure(EntityTypeBuilder<MealPlanPreference> builder)
    {
        // One row with a number and nothing to constrain: MealPlanManager keeps it within MealPlanRules.MinServings–MaxServings.
    }
}
