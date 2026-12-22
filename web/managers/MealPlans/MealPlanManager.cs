using web.Data.Models;
using web.Managers.MealPlans.Dtos;
using web.Managers.MealPlans.Interfaces;
using web.Managers.MealPlans.Rules;
using web.Managers.Recipes.Dtos;
using web.Managers.Recipes.Rules;
using web.Repositories.Dinners.Dtos;
using web.Repositories.Dinners.Interfaces;
using web.Repositories.MealPlanPreferences.Dtos;
using web.Repositories.MealPlanPreferences.Interfaces;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlans;

/// <summary>
/// The family's dinner plan – per day a main course and, if wanted, a starter, a dessert and an extra (groceries such as vegetables
/// to nibble on; only dinner, other meals are not planned). Shared by every screen (singleton): <see cref="Changed"/> tells the others when something is
/// planned, moved or removed.
/// </summary>
public sealed class MealPlanManager(
    IDinnerRepository dinnerRepository,
    IMealPlanPreferenceRepository preferenceRepository,
    ILogger<MealPlanManager> logger) : IMealPlanManager
{
    // One writer at a time: "move" reads both days and writes both, so two screens never mix their moves.
    private readonly SemaphoreSlim gate = new(1, 1);

    private volatile int servings = MealPlanRules.DefaultServings;

    public event Action? Changed;

    public int Servings => servings;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var stored = await preferenceRepository.GetAsync(cancellationToken);
        servings = MealPlanRules.ClampServings(stored?.Servings ?? 0);
        NotifyChanged();
    }

    public async Task<int> SetServingsAsync(int count, CancellationToken cancellationToken = default)
    {
        var clamped = Math.Clamp(count, MealPlanRules.MinServings, MealPlanRules.MaxServings);
        await gate.WaitAsync(cancellationToken);
        try
        {
            await preferenceRepository.SaveAsync(new MealPlanPreferenceDto { Servings = clamped }, cancellationToken);
            servings = clamped;
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged();
        return clamped;
    }

    public async Task<bool> SetDayServingsAsync(DateOnly date, int servings, CancellationToken cancellationToken = default)
    {
        int dishes;
        await gate.WaitAsync(cancellationToken);
        try
        {
            dishes = await dinnerRepository.SetServingsAsync(date, MealPlanRules.StoredDayServings(servings, this.servings), cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        if (dishes == 0)
        {
            return false;
        }

        NotifyChanged();
        return true;
    }

    public async Task<IReadOnlyDictionary<DateOnly, IReadOnlyList<DinnerDto>>> GetDishesAsync(DateOnly from, DateOnly toExclusive, CancellationToken cancellationToken = default)
    {
        var dishes = await dinnerRepository.GetRangeAsync(from, toExclusive, cancellationToken);
        return dishes
            .GroupBy(d => d.Date)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<DinnerDto>)[.. g.OrderBy(d => d.Course.Position())]);
    }

    public async Task<IReadOnlyList<EatenDish>> GetEatenAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        var dishes = await dinnerRepository.GetRangeAsync(DinnerHistory.Since(today), today, cancellationToken);
        return DinnerHistory.Eaten(dishes, today);
    }

    public Task<DinnerDto> PlanRecipeAsync(DateOnly date, DinnerCourse course, RecipeDto recipe, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        NotExtra(course);
        return SaveAsync(ToDinner(date, course, recipe), cancellationToken);
    }

    public Task<DinnerDto> PlanExtraAsync(DateOnly date, IEnumerable<string?> items, CancellationToken cancellationToken = default)
    {
        var cleaned = DinnerExtras.Clean(items);
        if (cleaned.Count == 0)
        {
            throw new ArgumentException("Vælg mindst én vare.", nameof(items));
        }

        return SaveAsync(new DinnerDto(date, DinnerCourse.Extra, null, DinnerExtras.Title(cleaned), Items: cleaned), cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetExtraItemsAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        // The coming weeks count too: an extra planned for next week was written by the family as well.
        var dishes = await dinnerRepository.GetRangeAsync(today.AddMonths(-DinnerExtras.MonthsBack), today.AddYears(1), cancellationToken);
        return DinnerExtras.OwnItems(dishes);
    }

    public async Task<IReadOnlyList<DinnerDto>> FillEmptyDaysAsync(IReadOnlyList<PlannedRecipe> recipes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipes);
        // A recipe, or an own dish with a title: anything else is left out.
        var wanted = recipes
            .Where(r => r is not null && (r.Recipe is not null || MealPlanRules.CleanTitle(r.Title) is not null))
            .DistinctBy(r => r.Date)
            .OrderBy(r => r.Date)
            .ToList();
        if (wanted.Count == 0)
        {
            return [];
        }

        List<DinnerDto> saved = [];
        await gate.WaitAsync(cancellationToken);
        try
        {
            // Read under the lock: a day the family planned while AI worked has a main course now and is left as it is.
            var planned = (await dinnerRepository.GetRangeAsync(wanted[0].Date, wanted[^1].Date.AddDays(1), cancellationToken)).ToLookup(d => d.Date);
            foreach (var (date, recipe, title) in wanted)
            {
                var day = planned[date].ToList();
                if (day.Any(d => d.Course == DinnerCourse.Main))
                {
                    continue;
                }

                var dish = recipe is not null
                    ? ToDinner(date, DinnerCourse.Main, recipe)
                    : new DinnerDto(date, DinnerCourse.Main, null, MealPlanRules.CleanTitle(title)!);
                dish = dish with { Servings = MealPlanRules.ServingsWhenSaved(dish, day) };
                await dinnerRepository.SaveAsync(dish, cancellationToken);
                saved.Add(dish);
            }
        }
        finally
        {
            gate.Release();
        }

        if (saved.Count > 0)
        {
            NotifyChanged();
        }

        return saved;
    }

    public async Task<int> RemoveIfUnchangedAsync(IReadOnlyList<DinnerDto> dishes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dishes);
        if (dishes.Count == 0)
        {
            return 0;
        }

        var removed = 0;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var from = dishes.Min(d => d.Date);
            var current = await dinnerRepository.GetRangeAsync(from, dishes.Max(d => d.Date).AddDays(1), cancellationToken);
            foreach (var dish in dishes)
            {
                if (current.Any(d => d.IsSameDishAs(dish)) && await dinnerRepository.DeleteAsync(dish.Date, dish.Course, cancellationToken) is not null)
                {
                    removed++;
                }
            }
        }
        finally
        {
            gate.Release();
        }

        if (removed > 0)
        {
            NotifyChanged();
        }

        return removed;
    }

    public Task<DinnerDto> PlanTextAsync(DateOnly date, DinnerCourse course, string title, CancellationToken cancellationToken = default)
    {
        NotExtra(course);
        var text = MealPlanRules.CleanTitle(title) ?? throw new ArgumentException("Skriv hvad I skal have.", nameof(title));
        return SaveAsync(new DinnerDto(date, course, null, text), cancellationToken);
    }

    public async Task<DinnerDto?> RemoveAsync(DateOnly date, DinnerCourse course, CancellationToken cancellationToken = default)
    {
        DinnerDto? removed;
        await gate.WaitAsync(cancellationToken);
        try
        {
            removed = await dinnerRepository.DeleteAsync(date, course, cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        if (removed is not null)
        {
            NotifyChanged();
        }

        return removed;
    }

    public Task<DinnerDto> RestoreAsync(DinnerDto dish, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dish);
        return SaveAsync(dish, cancellationToken);
    }

    public async Task MoveAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        if (from == to)
        {
            return;
        }

        await gate.WaitAsync(cancellationToken);
        try
        {
            var source = await dinnerRepository.GetRangeAsync(from, from.AddDays(1), cancellationToken);
            if (source.Count == 0)
            {
                return;
            }

            var target = await dinnerRepository.GetRangeAsync(to, to.AddDays(1), cancellationToken);
            await dinnerRepository.ReplaceDaysAsync([from, to], MealPlanRules.Move(source, target, from, to), cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged();
    }

    // An extra is groceries, never a recipe or a typed dish: it is planned with PlanExtraAsync.
    private static void NotExtra(DinnerCourse course)
    {
        if (course == DinnerCourse.Extra)
        {
            throw new ArgumentException("En ekstra er varer. Brug PlanExtraAsync.", nameof(course));
        }
    }

    // A recipe from Mambeno is kept with the dish, never copied into the recipe book.
    private static DinnerDto ToDinner(DateOnly date, DinnerCourse course, RecipeDto recipe)
    {
        var title = MealPlanRules.Limit(recipe.Title, RecipeDraft.MaxTitleLength);
        return recipe.IsFromMambeno
            ? new DinnerDto(date, course, null, title, recipe)
            : new DinnerDto(date, course, recipe.Id, title);
    }

    private async Task<DinnerDto> SaveAsync(DinnerDto dish, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            // The day keeps one number of people: a new dish gets the day's, and "Skift ret" keeps the replaced dish's.
            var day = await dinnerRepository.GetRangeAsync(dish.Date, dish.Date.AddDays(1), cancellationToken);
            dish = dish with { Servings = MealPlanRules.ServingsWhenSaved(dish, day) };
            await dinnerRepository.SaveAsync(dish, cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged();
        return dish;
    }

    private void NotifyChanged()
    {
        try
        {
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A MealPlanManager.Changed handler failed");
        }
    }
}
