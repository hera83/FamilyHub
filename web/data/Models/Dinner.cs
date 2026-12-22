namespace web.Data.Models;

/// <summary>One planned dish of a day's dinner. At most one per course per date (unique index).</summary>
public class Dinner : EntityBase
{
    /// <summary>The longest title: a recipe's title (as in the recipe book) or the family's own text.</summary>
    public const int MaxTitleLength = 200;

    /// <summary>The size of the column with a recipe from Mambeno as JSON (SQLite does not enforce it). A recipe is a few kilobytes.</summary>
    public const int MaxMambenoRecipeLength = 200_000;

    /// <summary>The size of the column with an extra's groceries as JSON (SQLite does not enforce it). 20 names of 60 characters fit.</summary>
    public const int MaxItemsLength = 2_000;

    public DateOnly Date { get; set; }

    public DinnerCourse Course { get; set; }

    /// <summary>The recipe in the recipe book. Null = a recipe from Mambeno (<see cref="MambenoRecipe"/>) or the family's own text ("Rester").</summary>
    public int? RecipeId { get; set; }

    /// <summary>The recipe's title when it was chosen (shown if the recipe book cannot be reached), or the typed text.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// A recipe from Mambeno, kept with the dish as JSON (the app's <c>RecipeDto</c>, camelCase) so it is never copied into the recipe
    /// book. Null for a recipe from the book or the family's own text.
    /// </summary>
    public string? MambenoRecipe { get; set; }

    /// <summary>
    /// How many people the day's dinner is for, when it is not the family's usual number (<c>MealPlanPreferences</c>). Null = the
    /// family's number. The same on every course of the day, so it follows the menu when days are moved or swapped.
    /// </summary>
    public int? Servings { get; set; }

    /// <summary>
    /// The groceries of an extra (<see cref="DinnerCourse.Extra"/>) as a JSON array of names, e.g. <c>["Agurk","Cherrytomater"]</c>.
    /// They go on the shopping list without amounts. Null for every other course.
    /// </summary>
    public string? Items { get; set; }
}
