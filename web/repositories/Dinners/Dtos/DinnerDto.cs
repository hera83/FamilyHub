using web.Data.Models;

namespace web.Repositories.Dinners.Dtos;

/// <summary>One dish of a day's dinner: a recipe from the recipe book (<paramref name="RecipeId"/>), or the family's own text.</summary>
/// <param name="Title">The recipe's title when it was chosen, or the typed text.</param>
public sealed record DinnerDto(DateOnly Date, DinnerCourse Course, int? RecipeId, string Title);
