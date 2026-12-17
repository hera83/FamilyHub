namespace web.Data.Models;

/// <summary>The family's meal plan settings, shared by every screen. One row.</summary>
public class MealPlanPreference : EntityBase
{
    /// <summary>How many people the family cooks for: the shopping list and the dishes' amounts are worked out for this number.</summary>
    public int Servings { get; set; }
}
