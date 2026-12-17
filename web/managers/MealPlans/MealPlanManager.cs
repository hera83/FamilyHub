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
/// The family's dinner plan – per day a main course and, if wanted, a starter and a dessert (only dinner; other meals
/// are not planned). Shared by every screen (singleton): <see cref="Changed"/> tells the others when something is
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
        var title = MealPlanRules.Limit(recipe.Title, RecipeDraft.MaxTitleLength);

        // A recipe from Mambeno is kept with the dish, never copied into the recipe book.
        return SaveAsync(recipe.IsFromMambeno
            ? new DinnerDto(date, course, null, title, recipe)
            : new DinnerDto(date, course, recipe.Id, title), cancellationToken);
    }

    public Task<DinnerDto> PlanTextAsync(DateOnly date, DinnerCourse course, string title, CancellationToken cancellationToken = default)
    {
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
