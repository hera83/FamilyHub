namespace web.Managers.Recipes.Dtos;

/// <summary>Sort order for recipe searches.</summary>
public enum RecipeSort
{
    /// <summary>A–Å.</summary>
    Title,

    /// <summary>Newest change first.</summary>
    LastModified,

    /// <summary>Quickest first (recipes without a time count as 0 and come first).</summary>
    TotalTime,
}
