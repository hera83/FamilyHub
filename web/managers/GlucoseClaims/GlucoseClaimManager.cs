using web.Data.Models;
using web.Infrastructure.Time;
using web.Managers.GlucoseClaims.Dtos;
using web.Managers.GlucoseClaims.Interfaces;
using web.Managers.GlucoseClaims.Rules;
using web.Repositories.GlucoseClaimFiles.Dtos;
using web.Repositories.GlucoseClaimFiles.Interfaces;
using web.Repositories.GlucoseClaimProfiles.Dtos;
using web.Repositories.GlucoseClaimProfiles.Interfaces;
using web.Repositories.GlucoseClaims.Dtos;
using web.Repositories.GlucoseClaims.Interfaces;
using web.Repositories.GlucoseDevices.Dtos;
using web.Repositories.GlucoseDevices.Interfaces;
using web.Services.ClaimForm;
using web.Services.ClaimForm.Interfaces;

namespace web.Managers.GlucoseClaims;

// Singleton (the project's deviation 4): one copy of the details, the claims and their files for every screen, written under one lock and
// replaced as a whole, so readers never see half a change. The details, the claims and the files are personal data: only ids, statuses,
// counts and sizes are logged.
public class GlucoseClaimManager(
    IGlucoseClaimProfileRepository profileRepository,
    IGlucoseClaimRepository claimRepository,
    IGlucoseClaimFileRepository fileRepository,
    IGlucoseDeviceRepository deviceRepository,
    IClaimFormService claimForm,
    IHubClock clock,
    ILogger<GlucoseClaimManager> logger) : IGlucoseClaimManager
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly SemaphoreSlim claimsWaiting = new(0);
    private volatile Snapshot current = new(new Dictionary<Guid, GlucoseClaimProfileDto>(), [], [], []);

    public event Action? Changed;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var profiles = await profileRepository.GetAllAsync(cancellationToken);
            var claims = await claimRepository.GetAllAsync(cancellationToken);

            // A claim that was being filled when the app stopped is filled again.
            var interrupted = 0;
            for (var i = 0; i < claims.Count; i++)
            {
                if (claims[i].State.Status == GlucoseClaimStatus.Filling &&
                    await claimRepository.SetStateAsync(claims[i].Id, claims[i].State with { Status = GlucoseClaimStatus.Queued }, cancellationToken) is { } queued)
                {
                    claims[i] = queued;
                    interrupted++;
                }
            }

            if (interrupted > 0)
            {
                logger.LogInformation("Glucose claims: {Count} interrupted while filling, queued again", interrupted);
            }

            // The files: none without a claim, none without the file on disk, and a filled form only on a claim that is filled
            // (a claim removed before the restart, or changed while its old PDF could not be deleted).
            var stray = await fileRepository.RemoveStrayAsync([.. claims.Select(x => x.Id)], cancellationToken);
            var outdated = await fileRepository.DeleteForClaimsAsync(
                [.. claims.Where(x => x.State.Status != GlucoseClaimStatus.Filled).Select(x => x.Id)], GlucoseClaimFileKind.FilledForm, cancellationToken);
            if (stray.Total + outdated > 0)
            {
                logger.LogInformation(
                    "Glucose claim files cleaned up: {RowsWithoutClaim} without a claim, {RowsWithoutFile} without a file, {FilesWithoutRow} without a row, {Outdated} outdated",
                    stray.RowsWithoutClaim, stray.RowsWithoutFile, stray.FilesWithoutRow, outdated);
            }

            var files = await fileRepository.GetAllAsync(cancellationToken);
            current = new Snapshot(profiles.ToDictionary(x => x.MemberId), claims, files, []);
        }
        finally
        {
            gate.Release();
        }

        Wake();
    }

    public GlucoseClaimProfileDto? GetProfile(Guid memberId) => current.Profiles.GetValueOrDefault(memberId);

    public bool IsProfileReady(Guid memberId) => ClaimProfileRules.IsReady(GetProfile(memberId));

    public async Task<SaveClaimProfileResult> SaveProfileAsync(
        Guid memberId, GlucoseClaimProfileDto profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (!ClaimProfileRules.IsValid(profile))
        {
            return SaveClaimProfileResult.Invalid;
        }

        var cleaned = ClaimProfileRules.Clean(profile) with { MemberId = memberId };
        await WriteAsync(async working =>
        {
            var existing = working.Profiles.GetValueOrDefault(memberId);
            if (cleaned.IsEmpty)
            {
                // Nothing filled in is the same as no details: no empty row.
                if (existing is null)
                {
                    return false;
                }

                await profileRepository.DeleteAsync(memberId, cancellationToken);
                working.Profiles.Remove(memberId);
                return true;
            }

            if (cleaned == existing)
            {
                return false;
            }

            await profileRepository.SaveAsync(cleaned, cancellationToken);
            working.Profiles[memberId] = cleaned;
            return true;
        }, cancellationToken);

        // The member's claims may have waited for the details.
        if (ClaimProfileRules.IsReady(cleaned) && current.Claims.Any(x => x.MemberId == memberId && x.State.Status == GlucoseClaimStatus.Queued))
        {
            Wake();
        }

        return SaveClaimProfileResult.Saved;
    }

    public IReadOnlyList<GlucoseClaimDto> GetClaims(Guid memberId) =>
        [.. current.Claims.Where(x => x.MemberId == memberId).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)];

    public GlucoseClaimDto? GetClaim(Guid id) => current.Claims.FirstOrDefault(x => x.Id == id);

    public GlucoseClaimDto? FindClaimForChange(Guid changeId) => current.Claims.LastOrDefault(x => x.ChangeId == changeId);

    public IReadOnlyList<GlucoseClaimFileDto> GetFiles(Guid claimId) =>
        [.. current.Files.Where(x => x.ClaimId == claimId).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)];

    public GlucoseClaimFileDto? GetFile(Guid id) => current.Files.FirstOrDefault(x => x.Id == id);

    public async Task<PreparedSensorClaim> PrepareAsync(GlucoseDeviceDto sensor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sensor);

        // The latest change is the sensor in use. A change from before step 71 has no row: then only the day it was put in is known.
        var change = await deviceRepository.GetLatestChangeAsync(sensor.MemberId, GlucoseDeviceKind.Sensor, cancellationToken);
        var details = SensorClaimRules.Prepare(change?.Product, change?.ChangedAt ?? sensor.ChangedAt, clock.Today, clock.TimeZone);
        return new PreparedSensorClaim(change?.Id, details);
    }

    public async Task<SaveSensorClaimResult> CreateClaimAsync(
        Guid memberId, Guid? changeId, GlucoseClaimDetailsDto details, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(details);
        if (!SensorClaimRules.IsValid(details, clock.Today))
        {
            return SaveSensorClaimResult.Invalid;
        }

        var cleaned = SensorClaimRules.Clean(details);
        GlucoseClaimDto? created = null;
        await WriteAsync(async working =>
        {
            created = await claimRepository.CreateAsync(memberId, changeId, cleaned, cancellationToken);
            working.Claims.Add(created);
            return true;
        }, cancellationToken);

        logger.LogInformation("Glucose claim {ClaimId} queued", created!.Id);
        Wake();
        return SaveSensorClaimResult.Saved;
    }

    public async Task<SaveSensorClaimResult> UpdateClaimAsync(Guid id, GlucoseClaimDetailsDto details, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(details);
        if (!SensorClaimRules.IsValid(details, clock.Today))
        {
            return SaveSensorClaimResult.Invalid;
        }

        var cleaned = SensorClaimRules.Clean(details);
        var result = SaveSensorClaimResult.NotFound;
        var queued = false;
        await WriteAsync(async working =>
        {
            var index = working.Claims.FindIndex(x => x.Id == id);
            if (index < 0)
            {
                return false;
            }

            result = SaveSensorClaimResult.Saved;
            if (working.Claims[index].Details == cleaned)
            {
                // Nothing changed: a claim that failed is tried again with "Prøv igen", not by saving it again.
                return false;
            }

            // Changed answers are filled in again, also on a claim that was filled.
            if (await claimRepository.UpdateAsync(id, cleaned, GlucoseClaimStateDto.Queued, cancellationToken) is not { } updated)
            {
                working.Claims.RemoveAt(index);
                result = SaveSensorClaimResult.NotFound;
                return true;
            }

            working.Claims[index] = updated;
            queued = true;

            // The filled form showed the old answers.
            await DeleteFilesAsync(working, [id], GlucoseClaimFileKind.FilledForm, cancellationToken);
            return true;
        }, cancellationToken);

        if (queued)
        {
            logger.LogInformation("Glucose claim {ClaimId} changed and queued again", id);
            Wake();
        }

        return result;
    }

    public async Task<bool> RetryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var retried = false;
        await WriteAsync(async working =>
        {
            var index = working.Claims.FindIndex(x => x.Id == id);
            if (index < 0)
            {
                return false;
            }

            // "Udfyld igen" on a filled claim without its PDF fills it again (and still never sends it).
            var claim = working.Claims[index];
            var waiting = claim.State is { Status: GlucoseClaimStatus.Queued, NextAttemptAt: not null };
            if (claim.State.Status != GlucoseClaimStatus.Failed && !waiting && !ClaimFileRules.IsMissingFilledForm(claim, working.Files))
            {
                return false;
            }

            if (await claimRepository.SetStateAsync(id, GlucoseClaimStateDto.Queued, cancellationToken) is not { } queued)
            {
                working.Claims.RemoveAt(index);
                return true;
            }

            working.Claims[index] = queued;
            retried = true;
            return true;
        }, cancellationToken);

        if (retried)
        {
            logger.LogInformation("Glucose claim {ClaimId} tried again", id);
            Wake();
        }

        return retried;
    }

    public async Task<GlucoseClaimDto?> RemoveClaimAsync(Guid id, CancellationToken cancellationToken = default)
    {
        GlucoseClaimDto? removed = null;
        await WriteAsync(async working =>
        {
            var index = working.Claims.FindIndex(x => x.Id == id);
            if (index < 0)
            {
                return false;
            }

            await claimRepository.DeleteAsync(id, cancellationToken);
            removed = working.Claims[index];
            working.Claims.RemoveAt(index);

            // The files stay a while, so "Fortryd" gets them back. CleanUpAsync deletes them afterwards.
            working.Removed.RemoveAll(x => x.ClaimId == id);
            working.Removed.Add(new RemovedClaim(id, removed.MemberId, clock.Now + ClaimFileRules.KeptAfterRemoval));
            return true;
        }, cancellationToken);

        if (removed is not null)
        {
            logger.LogInformation("Glucose claim {ClaimId} removed", id);
        }

        return removed;
    }

    public async Task RestoreClaimAsync(GlucoseClaimDto claim, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(claim);

        // A claim removed while it was being filled is filled again.
        var restored = claim.State.Status == GlucoseClaimStatus.Filling
            ? claim with { State = claim.State with { Status = GlucoseClaimStatus.Queued } }
            : claim;
        var added = false;
        await WriteAsync(async working =>
        {
            if (working.Claims.Any(x => x.Id == restored.Id))
            {
                return false;
            }

            await claimRepository.RestoreAsync(restored, cancellationToken);
            working.Claims.Add(restored);
            working.Removed.RemoveAll(x => x.ClaimId == restored.Id);
            working.Claims.Sort((a, b) => a.CreatedAt != b.CreatedAt ? a.CreatedAt.CompareTo(b.CreatedAt) : a.Id.CompareTo(b.Id));
            added = true;
            return true;
        }, cancellationToken);

        if (added)
        {
            logger.LogInformation("Glucose claim {ClaimId} restored", restored.Id);
            if (restored.State.Status == GlucoseClaimStatus.Queued)
            {
                Wake();
            }
        }
    }

    public Task RemoveMemberAsync(Guid memberId, CancellationToken cancellationToken = default) =>
        WriteAsync(async working =>
        {
            await profileRepository.DeleteAsync(memberId, cancellationToken);
            var deleted = await claimRepository.DeleteForMemberAsync(memberId, cancellationToken);
            List<Guid> claimIds =
            [
                .. working.Claims.Where(x => x.MemberId == memberId).Select(x => x.Id),
                .. working.Removed.Where(x => x.MemberId == memberId).Select(x => x.ClaimId),
            ];
            var removed = working.Profiles.Remove(memberId);
            removed |= working.Claims.RemoveAll(x => x.MemberId == memberId) > 0;
            working.Removed.RemoveAll(x => x.MemberId == memberId);

            // The files at once: the member is gone, and so is "Fortryd".
            var files = await fileRepository.DeleteForClaimsAsync(claimIds, cancellationToken: cancellationToken);
            removed |= working.Files.RemoveAll(x => claimIds.Contains(x.ClaimId)) > 0;
            if (deleted + files > 0)
            {
                logger.LogInformation("Glucose claims: {Count} deleted with the member, and {FileCount} files", deleted, files);
            }

            return removed;
        }, cancellationToken);

    public Task CleanUpAsync(CancellationToken cancellationToken = default) =>
        WriteAsync(async working =>
        {
            var now = clock.Now;
            var due = working.Removed
                .Where(x => x.DeleteFilesAt <= now && !working.Claims.Any(claim => claim.Id == x.ClaimId))
                .Select(x => x.ClaimId)
                .ToList();
            if (due.Count == 0)
            {
                return false;
            }

            var files = await fileRepository.DeleteForClaimsAsync(due, cancellationToken: cancellationToken);
            working.Files.RemoveAll(x => due.Contains(x.ClaimId));
            working.Removed.RemoveAll(x => due.Contains(x.ClaimId));
            if (files > 0)
            {
                logger.LogInformation("Glucose claims: {FileCount} files of {ClaimCount} removed claims deleted", files, due.Count);
            }

            return true;
        }, cancellationToken);

    public async Task WaitForClaimsAsync(CancellationToken cancellationToken = default)
    {
        await claimsWaiting.WaitAsync(cancellationToken);
        while (claimsWaiting.Wait(0))
        {
            // One wake-up is enough, however many claims came.
        }
    }

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        // Take the oldest claim in the queue that is due and whose member's details are ready, and mark it as being filled.
        GlucoseClaimDto? taken = null;
        GlucoseClaimProfileDto? profile = null;
        await WriteAsync(async working =>
        {
            var now = clock.Now;
            var next = working.Claims.FirstOrDefault(x =>
                x.State.Status == GlucoseClaimStatus.Queued &&
                (x.State.NextAttemptAt is not { } at || at <= now) &&
                ClaimProfileRules.IsReady(working.Profiles.GetValueOrDefault(x.MemberId)));
            if (next is null)
            {
                return false;
            }

            var index = working.Claims.IndexOf(next);
            if (await claimRepository.SetStateAsync(next.Id, next.State with { Status = GlucoseClaimStatus.Filling }, cancellationToken) is not { } marked)
            {
                working.Claims.RemoveAt(index);
                return true;
            }

            working.Claims[index] = marked;
            taken = marked;
            profile = working.Profiles[next.MemberId];
            return true;
        }, cancellationToken);

        if (taken is null || profile is null)
        {
            return false;
        }

        var outcome = await FillAsync(taken, profile, cancellationToken);

        // Save the outcome, unless the claim was changed or removed meanwhile: then it is in the queue again, or gone.
        await WriteAsync(async working =>
        {
            var index = working.Claims.FindIndex(x => x.Id == taken.Id);
            if (index < 0 || working.Claims[index].State.Status != GlucoseClaimStatus.Filling || working.Claims[index].Details != taken.Details)
            {
                return false;
            }

            // The PDF before the status, so a filled claim always has its filled form.
            var state = outcome.State;
            if (state.Status == GlucoseClaimStatus.Filled)
            {
                state = await SaveFilledFormAsync(working, taken, state, outcome.Pdf, cancellationToken);
            }

            if (await claimRepository.SetStateAsync(taken.Id, state, cancellationToken) is not { } saved)
            {
                working.Claims.RemoveAt(index);
                await DeleteFilesAsync(working, [taken.Id], null, cancellationToken);
                return true;
            }

            working.Claims[index] = saved;
            return true;
        }, cancellationToken);

        return true;
    }

    // Saves the filled form as a PDF with the claim (replacing an earlier one) and returns the state to save: filled, or failed when the
    // PDF could not be saved. Under the lock, so the claim cannot change meanwhile.
    private async Task<GlucoseClaimStateDto> SaveFilledFormAsync(
        Working working, GlucoseClaimDto claim, GlucoseClaimStateDto filled, byte[] pdf, CancellationToken cancellationToken)
    {
        try
        {
            using var content = new MemoryStream(pdf, writable: false);
            var file = await fileRepository.SaveAsync(new CreateGlucoseClaimFileDto
            {
                ClaimId = claim.Id,
                Kind = GlucoseClaimFileKind.FilledForm,
                OriginalFileName = ClaimFileRules.FilledFormName(filled.FilledAt ?? clock.Now, clock.TimeZone),
                ContentType = ClaimFileRules.PdfContentType,
            }, content, cancellationToken);
            working.Files.RemoveAll(x => x.ClaimId == claim.Id && x.Kind == GlucoseClaimFileKind.FilledForm);
            working.Files.Add(file);
            logger.LogInformation("Glucose claim {ClaimId}: the filled form is saved as a PDF ({SizeBytes} bytes)", claim.Id, file.SizeBytes);
            return filled;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's message is not logged: it could name a path. The filled form is persisted nowhere else.
            logger.LogWarning("Glucose claim {ClaimId}: the filled form could not be saved as a PDF ({ExceptionType})", claim.Id, ex.GetType().FullName);
            return new GlucoseClaimStateDto { Status = GlucoseClaimStatus.Failed, Problem = GlucoseClaimProblem.NotSaved, Attempts = claim.State.Attempts + 1 };
        }
    }

    // Deletes claims' files (one kind, or all) and forgets them. A failure is logged and left to the next start, which cleans up.
    private async Task DeleteFilesAsync(Working working, IReadOnlyCollection<Guid> claimIds, GlucoseClaimFileKind? kind, CancellationToken cancellationToken)
    {
        if (!working.Files.Any(x => claimIds.Contains(x.ClaimId) && (kind is null || x.Kind == kind)))
        {
            return;
        }

        try
        {
            await fileRepository.DeleteForClaimsAsync(claimIds, kind, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Glucose claims: files of {Count} claims could not be deleted ({ExceptionType}), cleaned up at the next start",
                claimIds.Count, ex.GetType().FullName);
        }

        working.Files.RemoveAll(x => claimIds.Contains(x.ClaimId) && (kind is null || x.Kind == kind));
    }

    // Fills the form (never sends it) and returns the claim's new state – filled with what the form would send, a retry later, or
    // failed – and the filled form as a PDF.
    private async Task<FillOutcome> FillAsync(GlucoseClaimDto claim, GlucoseClaimProfileDto profile, CancellationToken cancellationToken)
    {
        try
        {
            var response = await claimForm.FillAsync(SensorClaimMapping.ToFillRequest(profile, claim.Details), cancellationToken);
            var fields = SensorClaimMapping.ToFields(response);
            logger.LogInformation("Glucose claim {ClaimId} filled, not sent ({FieldCount} fields)", claim.Id, fields.Count);
            return new FillOutcome(new GlucoseClaimStateDto { Status = GlucoseClaimStatus.Filled, FilledAt = clock.Now, FilledFields = fields }, response.Pdf);
        }
        catch (ClaimFormException ex)
        {
            var problem = SensorClaimMapping.ToProblem(ex.Problem);
            var attempts = claim.State.Attempts + 1;
            var message = ex.Message.Length <= GlucoseClaim.MaxProblemMessageLength ? ex.Message : ex.Message[..GlucoseClaim.MaxProblemMessageLength];
            if (SensorClaimRules.IsTemporary(problem) && attempts < SensorClaimRules.MaxAttempts)
            {
                var nextAttempt = clock.Now + SensorClaimRules.RetryAfter;
                logger.LogWarning("Glucose claim {ClaimId} not filled ({Problem}), attempt {Attempt} of {MaxAttempts}, retry at {NextAttemptAt}",
                    claim.Id, problem, attempts, SensorClaimRules.MaxAttempts, nextAttempt);
                return new FillOutcome(new GlucoseClaimStateDto
                {
                    Status = GlucoseClaimStatus.Queued, Problem = problem, ProblemMessage = message, Attempts = attempts, NextAttemptAt = nextAttempt,
                }, []);
            }

            logger.LogWarning("Glucose claim {ClaimId} failed ({Problem}) after {Attempts} attempts", claim.Id, problem, attempts);
            return new FillOutcome(new GlucoseClaimStateDto { Status = GlucoseClaimStatus.Failed, Problem = problem, ProblemMessage = message, Attempts = attempts }, []);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's message is not logged: it could hold a value from the form.
            logger.LogError("Glucose claim {ClaimId} failed unexpectedly ({ExceptionType})", claim.Id, ex.GetType().FullName);
            return new FillOutcome(new GlucoseClaimStateDto
            {
                Status = GlucoseClaimStatus.Failed, Problem = GlucoseClaimProblem.Unexpected, Attempts = claim.State.Attempts + 1,
            }, []);
        }
    }

    private void Wake() => claimsWaiting.Release();

    // Runs one change under the lock on a copy, which replaces the state when the change is saved. Raises Changed when it changed anything.
    private async Task WriteAsync(Func<Working, Task<bool>> change, CancellationToken cancellationToken)
    {
        bool changed;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var working = new Working(current);
            changed = await change(working);
            if (changed)
            {
                current = working.ToSnapshot();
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

    private sealed record FillOutcome(GlucoseClaimStateDto State, byte[] Pdf);

    // A removed claim whose files are kept for "Fortryd" until DeleteFilesAt. In memory only: a restart deletes them.
    private sealed record RemovedClaim(Guid ClaimId, Guid MemberId, DateTimeOffset DeleteFilesAt);

    private sealed record Snapshot(
        IReadOnlyDictionary<Guid, GlucoseClaimProfileDto> Profiles,
        IReadOnlyList<GlucoseClaimDto> Claims,
        IReadOnlyList<GlucoseClaimFileDto> Files,
        IReadOnlyList<RemovedClaim> Removed);

    private sealed class Working(Snapshot snapshot)
    {
        public Dictionary<Guid, GlucoseClaimProfileDto> Profiles { get; } = new(snapshot.Profiles);

        /// <summary>Oldest first.</summary>
        public List<GlucoseClaimDto> Claims { get; } = [.. snapshot.Claims];

        /// <summary>The claims' files, also those of removed claims until they are deleted.</summary>
        public List<GlucoseClaimFileDto> Files { get; } = [.. snapshot.Files];

        public List<RemovedClaim> Removed { get; } = [.. snapshot.Removed];

        public Snapshot ToSnapshot() => new(Profiles, [.. Claims], [.. Files], [.. Removed]);
    }
}
