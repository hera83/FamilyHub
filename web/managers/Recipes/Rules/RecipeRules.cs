using web.Extensions;
using web.Managers.Recipes.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.Recipes.Rules;

/// <summary>The rules that belong to the recipe book's Dtos, so the Dtos stay plain data and the screens call them as before.</summary>
public static class RecipeRules
{
    extension(RecipeDto recipe)
    {
        public bool HasCategory => recipe.Category.Length > 0;

        public bool HasImage => !string.IsNullOrEmpty(recipe.ImageUrl);

        /// <summary>A recipe from Mambeno that the meal plan keeps with the dish – it is not in the recipe book.</summary>
        public bool IsFromMambeno => recipe.MambenoId is not null;

        /// <summary>The recipe says how many people it is for, so it can be scaled.</summary>
        public bool CanScale => recipe.Servings > 0;

        /// <summary>"45 min", or null when the recipe book has no time (0 = not filled in). Shown on the screen and on paper.</summary>
        public string? TimeText => recipe.TotalTimeMinutes > 0 ? DanishFormatHelper.Duration(TimeSpan.FromMinutes(recipe.TotalTimeMinutes)) : null;

        /// <summary>"4 personer", or null when not filled in.</summary>
        public string? ServingsText => recipe.Servings switch
        {
            <= 0 => null,
            1 => "1 person",
            var n => $"{n} personer",
        };
    }

    extension(RecipeIngredientDto ingredient)
    {
        /// <summary>
        /// A sub-heading inside the ingredient list, e.g. "Glasur:": no amount, no unit, ends with a colon.
        /// Shown as a heading and left out of shopping lists.
        /// </summary>
        public bool IsHeading => ingredient.Amount.Length == 0 && ingredient.Unit.Length == 0 && ingredient.Name.EndsWith(':');
    }

    extension(RecipeDifficulty difficulty)
    {
        /// <summary>The Danish word, which is also the value the recipe book expects.</summary>
        public string Label() => difficulty switch
        {
            RecipeDifficulty.Easy => "Let",
            RecipeDifficulty.Medium => "Middel",
            RecipeDifficulty.Hard => "Svær",
            _ => throw new ArgumentOutOfRangeException(nameof(difficulty)),
        };
    }

    extension(RecipeDraft)
    {
        /// <summary>A draft with everything from an existing recipe: the starting point for editing, and for "Fortryd" after a delete.</summary>
        public static RecipeDraft From(RecipeDto recipe)
        {
            ArgumentNullException.ThrowIfNull(recipe);
            return new RecipeDraft
            {
                Title = recipe.Title,
                CategoryId = recipe.CategoryId,
                Category = recipe.CategoryId is null && recipe.HasCategory ? recipe.Category : null,
                CategoryIcon = recipe.CategoryId is null && recipe.HasCategory ? recipe.CategoryIcon : null,
                PrepTimeMinutes = recipe.PrepTimeMinutes,
                CookTimeMinutes = recipe.CookTimeMinutes,
                Servings = recipe.Servings,
                Difficulty = recipe.Difficulty,
                Author = recipe.Author,
                Notes = recipe.Notes,
                Ingredients = [.. recipe.Ingredients.Select(i => new IngredientDraft { Amount = i.Amount, Unit = i.Unit, Name = i.Name })],
                Steps = [.. recipe.Steps],
            };
        }
    }

    /// <summary>"Let", "Middel" or "Svær" as a difficulty, otherwise null.</summary>
    public static RecipeDifficulty? ParseDifficulty(string? text) => text?.Trim() switch
    {
        "Let" => RecipeDifficulty.Easy,
        "Middel" => RecipeDifficulty.Medium,
        "Svær" => RecipeDifficulty.Hard,
        _ => null,
    };
}
