namespace web.Managers.MealPlanAi.Dtos;

/// <summary>Where a dish AI suggests comes from.</summary>
public enum AiDishSource
{
    /// <summary>The family's recipe book (the local copy).</summary>
    Book,

    /// <summary>Mambeno – kept with the dish on the meal plan, never copied into the book.</summary>
    Mambeno,

    /// <summary>
    /// The family's own dish without a recipe, from the last 12 weeks: only reused, never searched. Its id is its number in the run's
    /// list of dishes to reuse (<c>AiReuse.Plan</c>), for an own dish has no id of its own.
    /// </summary>
    Own,
}
