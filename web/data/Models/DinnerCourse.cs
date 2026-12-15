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
}
