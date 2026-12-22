using web.Data.Models;
using web.Managers.MealPlans.Dtos;
using web.Repositories.Dinners.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlans.Interfaces;

public interface IMealPlanManager
{
    /// <summary>Raised after the plan or its settings changed. May come from any thread – use <c>InvokeAsync</c>.</summary>
    event Action? Changed;

    /// <summary>
    /// How many people the family cooks for (<c>MealPlanRules.MinServings</c>–<c>MaxServings</c>, standard 4). The dishes' amounts,
    /// the printed recipe, the inspiration and the shopping list are worked out for it.
    /// </summary>
    int Servings { get; }

    /// <summary>Reads the settings from app.db. Called once in Program.cs at start-up.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves how many the family cooks for – kept within the limits – and returns the number saved.</summary>
    Task<int> SetServingsAsync(int count, CancellationToken cancellationToken = default);

    /// <summary>
    /// How many people one day's dinner is for (all its courses), when it differs from <see cref="Servings"/> – "only 4 today". Kept
    /// within the limits; the family's own number makes the day follow <see cref="Servings"/> again. False when the day has no dishes
    /// (nothing is saved). The number stays with the day's menu when it is moved or swapped, and new dishes on the day get it.
    /// </summary>
    Task<bool> SetDayServingsAsync(DateOnly date, int servings, CancellationToken cancellationToken = default);

    /// <summary>
    /// The dishes in [<paramref name="from"/>, <paramref name="toExclusive"/>), by date and in menu order
    /// (starter, main course, dessert, extra). Days without a plan are left out.
    /// </summary>
    Task<IReadOnlyDictionary<DateOnly, IReadOnlyList<DinnerDto>>> GetDishesAsync(DateOnly from, DateOnly toExclusive, CancellationToken cancellationToken = default);

    /// <summary>
    /// "Fået før": one <see cref="EatenDish"/> per dish on the meal plan in the last <c>DinnerHistory.MonthsBack</c> months before
    /// <paramref name="today"/> (today and coming days are not eaten yet), latest eaten first. As saved – "Vælg ret" looks them up in
    /// the recipe book with <c>DinnerHistory.Resolve</c>.
    /// </summary>
    Task<IReadOnlyList<EatenDish>> GetEatenAsync(DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>
    /// Plans a recipe as the day's <paramref name="course"/> – replaces that course if it was planned. A recipe from the recipe book is
    /// planned by its id; a recipe from Mambeno (<c>RecipeDto.MambenoId</c>) is kept whole with the dish and never copied into the book.
    /// Throws <see cref="ArgumentException"/> for <see cref="DinnerCourse.Extra"/> (use <see cref="PlanExtraAsync"/>).
    /// </summary>
    Task<DinnerDto> PlanRecipeAsync(DateOnly date, DinnerCourse course, RecipeDto recipe, CancellationToken cancellationToken = default);

    /// <summary>
    /// Plans the day's extra (<see cref="DinnerCourse.Extra"/>): groceries such as vegetables to nibble on, which go on the shopping
    /// list without amounts. Replaces the day's extra if it had one. The groceries are cleaned (<c>DinnerExtras.Clean</c>), the title is
    /// made from them (<c>DinnerExtras.Title</c>), and the day's number of people is kept. Throws <see cref="ArgumentException"/> when no
    /// grocery is left.
    /// </summary>
    Task<DinnerDto> PlanExtraAsync(DateOnly date, IEnumerable<string?> items, CancellationToken cancellationToken = default);

    /// <summary>
    /// The groceries the family has written in an extra themselves – not the suggestions (<c>DinnerExtras.Suggestions</c>) – from
    /// <c>DinnerExtras.MonthsBack</c> months before <paramref name="today"/> and through the coming weeks, so the picker can offer them
    /// again. Each once, the latest used first, at most <c>DinnerExtras.MaxItems</c>.
    /// </summary>
    Task<IReadOnlyList<string>> GetExtraItemsAsync(DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>
    /// Plans the recipes (or the family's own dishes, by title) as main courses – AI's proposal – but only on days that still have no
    /// main course when they are saved: a dish the family planned in the meantime is never replaced, and a day's starter and dessert
    /// stay. Each day gets its number of people as with <see cref="PlanRecipeAsync"/>. Only the first dish of a date is used. Returns
    /// the dishes saved (for "Fortryd" with <see cref="RemoveIfUnchangedAsync"/>) and sends <see cref="Changed"/> once, when anything was
    /// saved.
    /// </summary>
    Task<IReadOnlyList<DinnerDto>> FillEmptyDaysAsync(IReadOnlyList<PlannedRecipe> recipes, CancellationToken cancellationToken = default);

    /// <summary>
    /// "Fortryd" after AI filled days: removes each of <paramref name="dishes"/> that is still on its day and course as it was saved
    /// (<c>dish.IsSameDishAs</c>). A dish the family has changed, moved or removed since is left as it is. Returns how many were removed
    /// and sends <see cref="Changed"/> once, when any were.
    /// </summary>
    Task<int> RemoveIfUnchangedAsync(IReadOnlyList<DinnerDto> dishes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Plans the family's own dish ("Rester", "Pizza ude") as the day's <paramref name="course"/>. Throws <see cref="ArgumentException"/>
    /// without text and for <see cref="DinnerCourse.Extra"/> (use <see cref="PlanExtraAsync"/>).
    /// </summary>
    Task<DinnerDto> PlanTextAsync(DateOnly date, DinnerCourse course, string title, CancellationToken cancellationToken = default);

    /// <summary>Removes one dish right away – the day's other courses stay. Returns it, for "Fortryd" via <see cref="RestoreAsync"/>.</summary>
    Task<DinnerDto?> RemoveAsync(DateOnly date, DinnerCourse course, CancellationToken cancellationToken = default);

    /// <summary>"Fortryd": puts a removed dish back on its day.</summary>
    Task<DinnerDto> RestoreAsync(DinnerDto dish, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves the whole dinner on <paramref name="from"/> (starter, main course, dessert and extra) to <paramref name="to"/>.
    /// If <paramref name="to"/> already has dishes, the two days swap menus – so a changed schedule never loses a dish.
    /// </summary>
    Task MoveAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}
