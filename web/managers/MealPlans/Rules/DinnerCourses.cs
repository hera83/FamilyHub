using web.Data.Models;

namespace web.Managers.MealPlans.Rules;

/// <summary>Names and order of the courses – pure functions, unit-tested.</summary>
public static class DinnerCourses
{
    /// <summary>The order they are eaten – and shown: starter, main course, dessert and the extra (vegetables to nibble on).</summary>
    public static IReadOnlyList<DinnerCourse> MenuOrder { get; } = [DinnerCourse.Starter, DinnerCourse.Main, DinnerCourse.Dessert, DinnerCourse.Extra];

    /// <summary>"Forret", "Hovedret", "Dessert", "Ekstra".</summary>
    public static string Label(this DinnerCourse course) => course switch
    {
        DinnerCourse.Starter => "Forret",
        DinnerCourse.Dessert => "Dessert",
        DinnerCourse.Extra => "Ekstra",
        _ => "Hovedret",
    };

    /// <summary>Position in the menu, for sorting: starter, main course, dessert and the extra last.</summary>
    public static int Position(this DinnerCourse course) => course switch
    {
        DinnerCourse.Starter => 0,
        DinnerCourse.Main => 1,
        DinnerCourse.Dessert => 2,
        DinnerCourse.Extra => 3,
        _ => 1,
    };
}
