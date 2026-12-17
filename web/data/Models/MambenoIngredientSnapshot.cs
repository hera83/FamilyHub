namespace web.Data.Models;

/// <summary>
/// The local copy of Mambeno's ingredient list – which ingredients are staples – so the shopping list follows it, also after a
/// restart without internet. One row. <see cref="Content"/> is JSON: the copy is always read and replaced as a whole.
/// </summary>
public class MambenoIngredientSnapshot : EntityBase
{
    public const int MaxContentLength = 16 * 1024 * 1024;

    public string Content { get; set; } = string.Empty;
}
