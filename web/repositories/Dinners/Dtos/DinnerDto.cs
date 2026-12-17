using web.Data.Models;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Repositories.Dinners.Dtos;

/// <summary>
/// One dish of a day's dinner: a recipe from the recipe book (<paramref name="RecipeId"/>), a recipe from Mambeno kept with the dish
/// (<paramref name="MambenoRecipe"/>, never copied into the book), or the family's own text.
/// </summary>
/// <param name="Title">The recipe's title when it was chosen, or the typed text.</param>
/// <param name="MambenoRecipe">The whole recipe from Mambeno (<c>RecipeDto.MambenoId</c> is set) as it was when chosen. Null otherwise.</param>
/// <param name="Servings">The day's own number of people (the same on every course of the day). Null = the family's number.</param>
public sealed record DinnerDto(DateOnly Date, DinnerCourse Course, int? RecipeId, string Title, RecipeDto? MambenoRecipe = null, int? Servings = null);
