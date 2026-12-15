using web.Managers.Households.Interfaces;
using web.Managers.Households.Rules;
using web.Repositories.Households.Dtos;
using web.Repositories.Households.Interfaces;

namespace web.Managers.Households;

// Singleton (the project's deviation 4): one shared household for every screen, with an event when it changes.
public class HouseholdManager(IHouseholdRepository householdRepository, ILogger<HouseholdManager> logger) : IHouseholdManager
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private volatile HouseholdDto current = HouseholdDto.Empty;

    public HouseholdDto Current => current;

    public event Action<HouseholdDto>? Changed;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            current = HouseholdRules.Normalize(await householdRepository.GetAsync(cancellationToken) ?? HouseholdDto.Empty);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<HouseholdDto> UpdateAsync(Func<HouseholdDto, HouseholdDto> update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);

        HouseholdDto saved;
        await gate.WaitAsync(cancellationToken);
        try
        {
            saved = await householdRepository.SaveAsync(HouseholdRules.Normalize(update(current)), cancellationToken);
            current = saved;
        }
        finally
        {
            gate.Release();
        }

        Notify(saved);
        return saved;
    }

    private void Notify(HouseholdDto household)
    {
        if (Changed is not { } handlers)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList().Cast<Action<HouseholdDto>>())
        {
            try
            {
                handler(household);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Household change subscriber failed");
            }
        }
    }
}
