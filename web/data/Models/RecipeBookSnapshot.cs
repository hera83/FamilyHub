namespace web.Data.Models;

/// <summary>
/// The local copy of the recipe book, so the meal plan shows its recipes at once, also after a restart without internet. One row.
/// <see cref="Content"/> is JSON: the copy is always read and replaced as a whole.
/// </summary>
public class RecipeBookSnapshot : EntityBase
{
    public const int MaxContentLength = 64 * 1024 * 1024;

    public string Content { get; set; } = string.Empty;
}
