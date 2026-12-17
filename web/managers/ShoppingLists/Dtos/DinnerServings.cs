namespace web.Managers.ShoppingLists.Dtos;

/// <summary>A day whose dinner is for another number of people than the family's (<c>ShoppingList.OtherServings</c>).</summary>
public sealed record DinnerServings(DateOnly Date, int Servings);
