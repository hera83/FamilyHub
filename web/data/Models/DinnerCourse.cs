namespace web.Data.Models;

/// <summary>
/// Which part of the dinner a dish is. A day has at most one of each. Stored as text. The numbers are the old madplan.db's,
/// where dinners planned before courses existed are main courses (0).
/// </summary>
public enum DinnerCourse
{
    Main = 0,
    Starter = 1,
    Dessert = 2,

    /// <summary>
    /// A little extra on the menu, such as vegetables to nibble on (cucumber, cherry tomatoes, snack peppers). Not a recipe: the
    /// dish's <see cref="Dinner.Items"/> are the groceries, and they go on the shopping list without amounts.
    /// </summary>
    Extra = 3,
}
