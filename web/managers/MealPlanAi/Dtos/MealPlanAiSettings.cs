namespace web.Managers.MealPlanAi.Dtos;

/// <summary>The family's AI settings for the meal plan, as Madplan-indstillinger shows and changes them.</summary>
public sealed record MealPlanAiSettings
{
    /// <summary>Sunday morning, AI fills the empty days in the week after next (AI-autoforslag).</summary>
    public bool AutoSuggest { get; init; }

    /// <summary>The family's own words about the week (Ønsker til madplanen). Empty = no wishes. Never logged.</summary>
    public string Wish { get; init; } = string.Empty;

    /// <summary>How many of a week's dinners are dishes the family has had in the last 12 weeks (Genbrug, 0-7).</summary>
    public int ReuseCount { get; init; }

    /// <summary>AI takes dishes from Mambeno, new and reused (Mambeno). At least one of Mambeno and the recipe book is on.</summary>
    public bool UseMambeno { get; init; } = true;

    /// <summary>AI takes dishes from the recipe book, new and reused (Opskriftsbogen).</summary>
    public bool UseRecipeBook { get; init; } = true;

    /// <summary>AI reuses the family's own dishes without a recipe from the last 12 weeks (Egne retter). Never as new dishes.</summary>
    public bool UseOwnDishes { get; init; } = true;
}
