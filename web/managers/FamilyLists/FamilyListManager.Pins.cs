using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using web.Managers.FamilyLists.Dtos;
using web.Managers.FamilyLists.Rules;

namespace web.Managers.FamilyLists;

/// <summary>
/// The PIN codes: a list's code is stored only as a hash (<see cref="PasswordHasher{TUser}"/>). A right code gives the screen a
/// <see cref="ListAccess"/>, which is valid until the screen locks it, it expires, or the list's code is set, changed or removed.
/// Wrong codes are counted per list (and for the master PIN on its own) for every screen, and after
/// <see cref="FamilyListRules.FreeAttempts"/> the screens must wait. All of it is kept in memory: a restart locks every list.
/// </summary>
public sealed partial class FamilyListManager
{
    public const string MasterPinKey = "Lists:MasterPin";

    // PasswordHasher (V3) does not use the user; it only needs a class.
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly object HashUser = new();

    private readonly System.Threading.Lock pinLock = new();
    private readonly Dictionary<Guid, Grant> grants = [];
    private readonly Dictionary<Guid, Failures> listFailures = [];
    private Failures masterFailures;

    // Only the master PIN's SHA-256, compared in constant time. Null = not set up or not 4-8 digits.
    private readonly byte[]? masterPinHash = FamilyListRules.IsValidMasterPin(configuration[MasterPinKey]?.Trim())
        ? Sha256(configuration[MasterPinKey]!.Trim())
        : null;

    public bool IsMasterPinConfigured => masterPinHash is not null;

    public bool IsValid(ListAccess? access)
    {
        if (access is null)
        {
            return false;
        }

        lock (pinLock)
        {
            return grants.TryGetValue(access.Token, out var grant) && grant.ListId == access.ListId && grant.ExpiresAt > time.GetUtcNow();
        }
    }

    public void Lock(ListAccess? access)
    {
        if (access is null)
        {
            return;
        }

        lock (pinLock)
        {
            grants.Remove(access.Token);
        }
    }

    public async Task<PinAttempt> UnlockAsync(Guid id, string pin, CancellationToken cancellationToken = default)
    {
        if (WaitFor(id) is { } wait)
        {
            return new PinAttempt(PinAttemptResult.Throttled, RetryAfter: wait);
        }

        var lockDto = await repository.GetLockAsync(id, cancellationToken);
        if (lockDto is null)
        {
            return PinAttempt.NotFound;
        }

        if (lockDto.PinHash is null)
        {
            return PinAttempt.NotLocked;
        }

        if (FamilyListRules.IsValidPin(pin) && Hasher.VerifyHashedPassword(HashUser, lockDto.PinHash, pin) != PasswordVerificationResult.Failed)
        {
            lock (pinLock)
            {
                listFailures.Remove(id);
            }

            return new PinAttempt(PinAttemptResult.Unlocked, IssueAccess(id));
        }

        return new PinAttempt(PinAttemptResult.WrongPin, RetryAfter: CountFailure(id));
    }

    public async Task<PinAttempt> ResetPinAsync(Guid id, string masterPin, string newPin, CancellationToken cancellationToken = default)
    {
        if (masterPinHash is null)
        {
            return PinAttempt.Unavailable;
        }

        RequirePin(newPin);
        if (WaitForMaster() is { } wait)
        {
            return new PinAttempt(PinAttemptResult.Throttled, RetryAfter: wait);
        }

        if (!CryptographicOperations.FixedTimeEquals(Sha256(masterPin ?? ""), masterPinHash))
        {
            return new PinAttempt(PinAttemptResult.WrongPin, RetryAfter: CountMasterFailure());
        }

        lock (pinLock)
        {
            masterFailures = default;
        }

        ListAccess access;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var lockDto = await repository.GetLockAsync(id, cancellationToken);
            if (lockDto is null)
            {
                return PinAttempt.NotFound;
            }

            if (lockDto.PinHash is null)
            {
                return PinAttempt.NotLocked;
            }

            await repository.SetPinHashAsync(id, Hasher.HashPassword(HashUser, newPin), cancellationToken);
            access = ReplaceAccess(id);
        }
        finally
        {
            gate.Release();
        }

        logger.LogInformation("The master PIN set a new PIN code on list {ListId}", id);
        NotifyChanged(id);
        return new PinAttempt(PinAttemptResult.Unlocked, access);
    }

    public async Task<ListAccess?> SetPinAsync(Guid id, ListAccess? access, string newPin, CancellationToken cancellationToken = default)
    {
        RequirePin(newPin);
        ListAccess newAccess;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var lockDto = await repository.GetLockAsync(id, cancellationToken);
            if (lockDto is null || !HasAccess(id, lockDto.PinHash is not null, access))
            {
                return null;
            }

            await repository.SetPinHashAsync(id, Hasher.HashPassword(HashUser, newPin), cancellationToken);
            newAccess = ReplaceAccess(id);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged(id);
        return newAccess;
    }

    public async Task<RemovedListPin?> RemovePinAsync(Guid id, ListAccess? access, CancellationToken cancellationToken = default)
    {
        RemovedListPin removed;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var lockDto = await repository.GetLockAsync(id, cancellationToken);
            if (lockDto?.PinHash is not { } pinHash || !HasAccess(id, isLocked: true, access))
            {
                return null;
            }

            await repository.SetPinHashAsync(id, null, cancellationToken);
            ForgetList(id);
            removed = new RemovedListPin(id, pinHash);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged(id);
        return removed;
    }

    public async Task<ListAccess?> RestorePinAsync(RemovedListPin removed, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(removed);
        ListAccess access;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var lockDto = await repository.GetLockAsync(removed.ListId, cancellationToken);
            if (lockDto is null || lockDto.PinHash is not null)
            {
                return null;
            }

            await repository.SetPinHashAsync(removed.ListId, removed.PinHash, cancellationToken);
            access = ReplaceAccess(removed.ListId);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged(removed.ListId);
        return access;
    }

    /// <summary>Everybody may see a list without a code; a locked list needs a valid access to exactly that list.</summary>
    private bool HasAccess(Guid listId, bool isLocked, ListAccess? access) =>
        !isLocked || (access?.ListId == listId && IsValid(access));

    private ListAccess IssueAccess(Guid listId)
    {
        var now = time.GetUtcNow();
        var token = Guid.NewGuid();
        lock (pinLock)
        {
            // Expired accesses are cleared away here, so the dictionary never grows with screens that never locked.
            foreach (var expired in grants.Where(g => g.Value.ExpiresAt <= now).Select(g => g.Key).ToList())
            {
                grants.Remove(expired);
            }

            grants[token] = new Grant(listId, now + FamilyListRules.AccessLifetime);
        }

        return new ListAccess(listId, token);
    }

    /// <summary>A new code: every screen's access to the list stops working, the wrong codes are forgotten, and this screen gets a new access.</summary>
    private ListAccess ReplaceAccess(Guid listId)
    {
        ForgetList(listId);
        return IssueAccess(listId);
    }

    /// <summary>The list's accesses and wrong codes are forgotten (new code, no code, or deleted).</summary>
    private void ForgetList(Guid listId)
    {
        lock (pinLock)
        {
            foreach (var token in grants.Where(g => g.Value.ListId == listId).Select(g => g.Key).ToList())
            {
                grants.Remove(token);
            }

            listFailures.Remove(listId);
        }
    }

    private TimeSpan? WaitFor(Guid listId)
    {
        lock (pinLock)
        {
            return listFailures.TryGetValue(listId, out var failures) ? Remaining(failures) : null;
        }
    }

    private TimeSpan? WaitForMaster()
    {
        lock (pinLock)
        {
            return Remaining(masterFailures);
        }
    }

    private TimeSpan? Remaining(Failures failures) =>
        failures.BlockedUntil is { } until && until > time.GetUtcNow() ? until - time.GetUtcNow() : null;

    /// <summary>One more wrong code for the list. The wait it starts, if any.</summary>
    private TimeSpan? CountFailure(Guid listId)
    {
        Failures failures;
        lock (pinLock)
        {
            failures = Next(listFailures.GetValueOrDefault(listId));
            listFailures[listId] = failures;
        }

        if (failures.Wait is { } wait)
        {
            logger.LogWarning("List {ListId}: {Failures} wrong PIN codes in a row, every screen waits {Seconds} s", listId, failures.Count, (int)wait.TotalSeconds);
        }

        return failures.Wait;
    }

    private TimeSpan? CountMasterFailure()
    {
        Failures failures;
        lock (pinLock)
        {
            failures = Next(masterFailures);
            masterFailures = failures;
        }

        if (failures.Wait is { } wait)
        {
            logger.LogWarning("{Failures} wrong master PIN codes in a row, every screen waits {Seconds} s", failures.Count, (int)wait.TotalSeconds);
        }

        return failures.Wait;
    }

    private Failures Next(Failures failures)
    {
        var count = failures.Count + 1;
        var wait = FamilyListRules.PinWait(count);
        return new Failures(count, wait is null ? null : time.GetUtcNow() + wait, wait);
    }

    private static void RequirePin(string? pin)
    {
        if (!FamilyListRules.IsValidPin(pin))
        {
            throw new ArgumentException($"Pinkoden skal være {FamilyListRules.PinLength} cifre.", nameof(pin));
        }
    }

    private static byte[] Sha256(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));

    private sealed record Grant(Guid ListId, DateTimeOffset ExpiresAt);

    private readonly record struct Failures(int Count, DateTimeOffset? BlockedUntil, TimeSpan? Wait);
}
