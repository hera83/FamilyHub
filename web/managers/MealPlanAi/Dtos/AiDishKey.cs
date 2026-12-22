namespace web.Managers.MealPlanAi.Dtos;

/// <summary>
/// A dish AI can suggest: a recipe in the book or at Mambeno, by its id there, or the family's own dish by its number in the list of
/// dishes to reuse. The model sees and writes it as text ("bog:12", "mambeno:345", "egen:1", <c>AiDishKeys</c>).
/// </summary>
public readonly record struct AiDishKey(AiDishSource Source, int Id);
