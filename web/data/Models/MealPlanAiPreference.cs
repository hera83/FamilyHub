namespace web.Data.Models;

/// <summary>
/// The family's settings for the AI suggestions on the meal plan, shared by every screen, and where Sunday's run has got to. One row,
/// written only by <c>MealPlanAiManager</c> (its own table, so it never overwrites <see cref="MealPlanPreference"/>).
/// </summary>
public class MealPlanAiPreference : EntityBase
{
    /// <summary>The longest wish the family can write.</summary>
    public const int MaxWishLength = 500;

    /// <summary>Sunday morning, AI fills the empty days in the week after next.</summary>
    public bool AutoSuggest { get; set; }

    /// <summary>The family's own words about the week, e.g. "2 pastaretter om ugen". Empty = no wishes. Never logged.</summary>
    public string Wish { get; set; } = string.Empty;

    /// <summary>How many of a week's dinners are dishes the family has had in the last 12 weeks (0-7).</summary>
    public int ReuseCount { get; set; }

    /// <summary>AI takes dishes from Mambeno: new dinners and Mambeno's dishes from the last 12 weeks.</summary>
    public bool UseMambeno { get; set; } = true;

    /// <summary>AI takes dishes from the recipe book: new dinners and the book's dishes from the last 12 weeks.</summary>
    public bool UseRecipeBook { get; set; } = true;

    /// <summary>AI reuses the family's own dishes (no recipe) from the last 12 weeks. Never as new dishes.</summary>
    public bool UseOwnDishes { get; set; } = true;

    /// <summary>The Monday of the last week Sunday's run has planned. Null = none yet.</summary>
    public DateOnly? AutoPlannedThrough { get; set; }

    /// <summary>The Sunday the run last ran for. Null = never.</summary>
    public DateOnly? LastAutoRun { get; set; }
}
