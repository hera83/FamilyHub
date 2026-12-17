namespace web.Repositories.MealPlanPreferences.Dtos;

/// <summary>The family's meal plan settings as stored. <c>MealPlanManager</c> keeps them within the limits before they are saved.</summary>
public sealed record MealPlanPreferenceDto
{
    /// <summary>How many people the family cooks for.</summary>
    public int Servings { get; init; }
}
