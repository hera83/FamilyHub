using web.Managers.GlucoseClaims.Dtos;
using web.Managers.GlucoseClaims.Interfaces;
using web.Managers.GlucoseClaims.Rules;
using web.Repositories.GlucoseClaimProfiles.Dtos;
using web.Repositories.GlucoseClaimProfiles.Interfaces;

namespace web.Managers.GlucoseClaims;

// Singleton (the project's deviation 4): one copy of the details for every screen, written under one lock and replaced as a whole,
// so readers never see half a change. The details are personal data and are never logged.
public class GlucoseClaimManager(
    IGlucoseClaimProfileRepository profileRepository,
    ILogger<GlucoseClaimManager> logger) : IGlucoseClaimManager
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private volatile IReadOnlyDictionary<Guid, GlucoseClaimProfileDto> profiles = new Dictionary<Guid, GlucoseClaimProfileDto>();

    public event Action? Changed;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var saved = await profileRepository.GetAllAsync(cancellationToken);
            profiles = saved.ToDictionary(x => x.MemberId);
        }
        finally
        {
            gate.Release();
        }
    }

    public GlucoseClaimProfileDto? GetProfile(Guid memberId) => profiles.GetValueOrDefault(memberId);

    public async Task<SaveClaimProfileResult> SaveProfileAsync(
        Guid memberId, GlucoseClaimProfileDto profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (!ClaimProfileRules.IsValid(profile))
        {
            return SaveClaimProfileResult.Invalid;
        }

        var cleaned = ClaimProfileRules.Clean(profile) with { MemberId = memberId };
        await WriteAsync(async current =>
        {
            var existing = current.GetValueOrDefault(memberId);
            if (cleaned.IsEmpty)
            {
                // Nothing filled in is the same as no details: no empty row.
                if (existing is null)
                {
                    return false;
                }

                await profileRepository.DeleteAsync(memberId, cancellationToken);
                current.Remove(memberId);
                return true;
            }

            if (cleaned == existing)
            {
                return false;
            }

            await profileRepository.SaveAsync(cleaned, cancellationToken);
            current[memberId] = cleaned;
            return true;
        }, cancellationToken);

        return SaveClaimProfileResult.Saved;
    }

    public Task RemoveMemberAsync(Guid memberId, CancellationToken cancellationToken = default) =>
        WriteAsync(async current =>
        {
            await profileRepository.DeleteAsync(memberId, cancellationToken);
            return current.Remove(memberId);
        }, cancellationToken);

    // Runs one change under the lock on a copy, which replaces the details when the change is saved. Raises Changed when it changed anything.
    private async Task WriteAsync(Func<Dictionary<Guid, GlucoseClaimProfileDto>, Task<bool>> change, CancellationToken cancellationToken)
    {
        bool changed;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var copy = new Dictionary<Guid, GlucoseClaimProfileDto>(profiles);
            changed = await change(copy);
            if (changed)
            {
                profiles = copy;
            }
        }
        finally
        {
            gate.Release();
        }

        if (changed)
        {
            Notify();
        }
    }

    private void Notify()
    {
        if (Changed is not { } handlers)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList().Cast<Action>())
        {
            try
            {
                handler();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Glucose claim change subscriber failed");
            }
        }
    }
}
