namespace web.Repositories.MealPlanAiPreferences.Dtos;

/// <summary>
/// The family's AI settings for the meal plan and where Sunday's run has got to, as stored. <c>MealPlanAiManager</c> keeps them within
/// the limits before they are saved.
/// </summary>
public sealed record MealPlanAiPreferenceDto
{
    /// <summary>Sunday morning, AI fills the empty days in the week after next.</summary>
    public bool AutoSuggest { get; init; }

    /// <summary>The family's own words about the week. Empty = no wishes. Never logged.</summary>
    public string Wish { get; init; } = string.Empty;

    /// <summary>How many of a week's dinners are dishes the family has had before (0-7).</summary>
    public int ReuseCount { get; init; }

    /// <summary>The Monday of the last week Sunday's run has planned. Null = none yet.</summary>
    public DateOnly? AutoPlannedThrough { get; init; }

    /// <summary>The Sunday the run last ran for. Null = never.</summary>
    public DateOnly? LastAutoRun { get; init; }
}
