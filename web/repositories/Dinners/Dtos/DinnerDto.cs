using web.Data.Models;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Repositories.Dinners.Dtos;

/// <summary>
/// One dish of a day's dinner: a recipe from the recipe book (<paramref name="RecipeId"/>), a recipe from Mambeno kept with the dish
/// (<paramref name="MambenoRecipe"/>, never copied into the book), the family's own text, or an extra (<see cref="DinnerCourse.Extra"/>)
/// with its groceries in <paramref name="Items"/>.
/// </summary>
/// <param name="Title">The recipe's title when it was chosen, the typed text, or an extra's groceries as one line.</param>
/// <param name="MambenoRecipe">The whole recipe from Mambeno (<c>RecipeDto.MambenoId</c> is set) as it was when chosen. Null otherwise.</param>
/// <param name="Servings">The day's own number of people (the same on every course of the day). Null = the family's number.</param>
/// <param name="Items">
/// An extra's groceries (e.g. "Agurk", "Cherrytomater"), which go on the shopping list without amounts. Null for every other course.
/// A list compares by reference, so compare dishes with <c>IsSameDishAs</c> (the title follows the items), not with <c>==</c>.
/// </param>
public sealed record DinnerDto(
    DateOnly Date,
    DinnerCourse Course,
    int? RecipeId,
    string Title,
    RecipeDto? MambenoRecipe = null,
    int? Servings = null,
    IReadOnlyList<string>? Items = null);
