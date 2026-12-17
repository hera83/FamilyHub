using web.Data.Models;
using web.Managers.Recipes.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.Recipes.Interfaces;

/// <summary>
/// The family's recipe book, shared by every screen (singleton). Keeps a copy of every recipe and the lookups in app.db, so the meal plan
/// shows recipes at once, also after a restart without internet. Reads come from the copy; writes go straight to the recipe book and
/// update the copy. Also the inspiration from Mambeno, which is copied into the recipe book when chosen. <c>RecipeSyncWorker</c> refreshes
/// the copy in the background, and <see cref="Changed"/> tells the screens.
/// </summary>
public interface IRecipeManager
{
    /// <summary>Raised after anything changed (recipes, categories, status). May come from any thread: use <c>InvokeAsync</c>.</summary>
    event Action? Changed;

    /// <summary>The recipe book's key and address are in place. Checked at start-up and at every refresh.</summary>
    bool IsConfigured { get; }

    /// <summary>Mambeno is set up, so the inspiration can be shown. Checked at start-up and at every refresh.</summary>
    bool HasInspiration { get; }

    RecipeSyncStatus Status { get; }

    /// <summary>The book has been fetched at least once (now or before a restart).</summary>
    bool HasData { get; }

    /// <summary>Every recipe, A–Å.</summary>
    IReadOnlyList<RecipeDto> Recipes { get; }

    /// <summary>Categories A–Å with recipe counts.</summary>
    IReadOnlyList<RecipeCategoryDto> Categories { get; }

    /// <summary>Difficulties, categories, units and ingredient names, for pickers and suggestions.</summary>
    RecipeLookupsDto Lookups { get; }

    RecipeDto? Find(int id);

    RecipeCategoryDto? FindCategory(int id);

    /// <summary>Searches the local copy (instant, offline). Every match, sorted.</summary>
    IReadOnlyList<RecipeDto> Search(RecipeQuery query);

    /// <summary>Reads the local copy from app.db and checks the configuration. Called once at start-up.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Fetches the whole book now. False if it failed (<see cref="Status"/> says why); the old copy stays.</summary>
    Task<bool> RefreshAsync(CancellationToken cancellationToken = default);

    /// <summary>Fetches one recipe again. Null if it has been deleted, and then it leaves the copy too.</summary>
    Task<RecipeDto?> ReloadRecipeAsync(int id, CancellationToken cancellationToken = default);

    Task<RecipeDto> CreateRecipeAsync(RecipeDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Replaces the recipe's fields, ingredients and steps. Start from <c>RecipeDraft.From(recipe)</c>.</summary>
    Task<RecipeDto> UpdateRecipeAsync(int id, RecipeDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Deletes the recipe at once (with its photo). Returns what was deleted, for "Fortryd". Already gone counts as deleted.</summary>
    Task<RecipeDto?> DeleteRecipeAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>"Fortryd" after a delete: creates the recipe again. It gets a new id, and the photo is gone.</summary>
    Task<RecipeDto> RestoreRecipeAsync(RecipeDto deleted, CancellationToken cancellationToken = default);

    /// <summary>Uploads or replaces the photo (jpg, png, webp, gif, at most 10 MB).</summary>
    Task<RecipeDto> SetRecipeImageAsync(int id, Stream image, string fileName, CancellationToken cancellationToken = default);

    Task RemoveRecipeImageAsync(int id, CancellationToken cancellationToken = default);

    Task<RecipeCategoryDto> CreateCategoryAsync(RecipeCategoryDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Renames the category and/or changes its icon. Every recipe in it follows.</summary>
    Task<RecipeCategoryDto> UpdateCategoryAsync(int id, RecipeCategoryDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Deletes the category. Its recipes are kept, without a category. Returns what was deleted, for "Fortryd".</summary>
    Task<RecipeCategoryDto?> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Mambeno's categories with their recipe counts. Throws <c>MambenoException</c>.</summary>
    Task<IReadOnlyList<MambenoCategory>> GetInspirationCategoriesAsync(CancellationToken cancellationToken = default);

    /// <summary>One page of Mambeno recipes. Throws <c>MambenoException</c>.</summary>
    Task<MambenoRecipePage> SearchInspirationAsync(MambenoQuery query, CancellationToken cancellationToken = default);

    /// <summary>The recipe book's copy of a Mambeno recipe (same title), or null if it has not been copied.</summary>
    RecipeDto? FindInBook(MambenoRecipe recipe);

    /// <summary>
    /// Copies a Mambeno recipe into the recipe book in a category the book has, or returns the copy that is already there.
    /// A copy without a photo gets Mambeno's picture in the background (downloaded and uploaded to the recipe book); a failure is
    /// only logged, and the family's own photo is never replaced.
    /// </summary>
    Task<RecipeDto> CopyInspirationAsync(MambenoRecipe recipe, DinnerCourse course, CancellationToken cancellationToken = default);
}
