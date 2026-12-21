namespace web.Managers.MealPlanAi.Dtos;

/// <summary>Where a dish AI suggests comes from.</summary>
public enum AiDishSource
{
    /// <summary>The family's recipe book (the local copy).</summary>
    Book,

    /// <summary>Mambeno – kept with the dish on the meal plan, never copied into the book.</summary>
    Mambeno,
}
