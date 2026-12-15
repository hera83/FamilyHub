namespace web.Data.Models;

/// <summary>One planned dish of a day's dinner. At most one per course per date (unique index).</summary>
public class Dinner : EntityBase
{
    /// <summary>The longest title: a recipe's title (as in the recipe book) or the family's own text.</summary>
    public const int MaxTitleLength = 200;

    public DateOnly Date { get; set; }

    public DinnerCourse Course { get; set; }

    /// <summary>The recipe in the recipe book. Null = the family's own text ("Rester").</summary>
    public int? RecipeId { get; set; }

    /// <summary>The recipe's title when it was chosen (shown if the recipe book cannot be reached), or the typed text.</summary>
    public string Title { get; set; } = string.Empty;
}
