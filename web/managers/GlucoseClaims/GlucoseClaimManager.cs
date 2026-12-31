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

    public bool SendsForReal => claimForm.SendsForReal;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var profiles = await profileRepository.GetAllAsync(cancellationToken);
            var claims = await claimRepository.GetAllAsync(cancellationToken);

            // A claim that was being filled when the app stopped is filled again. One that was being sent may have been received, so it is
            // never sent again by itself.
            var interrupted = 0;
            for (var i = 0; i < claims.Count; i++)
            {
                GlucoseClaimStatus? after = claims[i].State.Status switch
                {
                    GlucoseClaimStatus.Filling => GlucoseClaimStatus.Queued,
                    GlucoseClaimStatus.Sending => GlucoseClaimStatus.SendUnconfirmed,
                    _ => null,
                };
                if (after is null || await claimRepository.SetStateAsync(claims[i].Id, claims[i].State with { Status = after.Value }, cancellationToken) is not { } changed)
                {
                    continue;
                }

                claims[i] = changed;
                interrupted++;
                if (after == GlucoseClaimStatus.SendUnconfirmed)
                {
                    logger.LogWarning("Glucose claim {ClaimId} was being sent when the app stopped: nobody knows whether it was received", changed.Id);
                }
            }

            if (interrupted > 0)
            {
                logger.LogInformation("Glucose claims: {Count} interrupted while they were filled or sent", interrupted);
            }

            // The files: none without a claim, none without the file on disk, and a filled form only on a claim that is filled (or sent)
            // (a claim removed before the restart, or changed while its old PDF could not be deleted).
            var stray = await fileRepository.RemoveStrayAsync([.. claims.Select(x => x.Id)], cancellationToken);
            var outdated = await fileRepository.DeleteForClaimsAsync(
                [.. claims.Where(x => !SensorClaimRules.IsFilledIn(x.State.Status)).Select(x => x.Id)], GlucoseClaimFileKind.FilledForm, cancellationToken);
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

    public async Task<GlucoseClaimDto?> FindClaimForSensorAsync(GlucoseDeviceDto sensor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sensor);
        var changeId = await LatestChangeIdAsync(sensor.MemberId, cancellationToken);
        return current.Claims.LastOrDefault(x => x.MemberId == sensor.MemberId && x.ChangeId == changeId);
    }

    public async Task<bool> IsForCurrentSensorAsync(GlucoseClaimDto claim, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(claim);
        return claim.ChangeId == await LatestChangeIdAsync(claim.MemberId, cancellationToken);
    }

    // Null when the sensor was put in before step 71 (no row): its claims have no change either, so null matches null.
    private async Task<Guid?> LatestChangeIdAsync(Guid memberId, CancellationToken cancellationToken) =>
        (await deviceRepository.GetLatestChangeAsync(memberId, GlucoseDeviceKind.Sensor, cancellationToken))?.Id;

    public IReadOnlyList<GlucoseClaimFileDto> GetFiles(Guid claimId) =>
        // By kind and not by time: the two PDFs of a sending are saved at the same moment.
        [.. current.Files.Where(x => x.ClaimId == claimId).OrderBy(x => x.Kind)];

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
        Guid memberId, Guid? changeId, GlucoseClaimDetailsDto details, bool sendWhenFilled = false, CancellationToken cancellationToken = default)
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
            // Two screens that press »Reklamér« on the same sensor make one claim: both would be sent.
            if (changeId is not null && working.Claims.Any(x => x.MemberId == memberId && x.ChangeId == changeId))
            {
                return false;
            }

            created = await claimRepository.CreateAsync(memberId, changeId, cleaned, sendWhenFilled, cancellationToken);
            working.Claims.Add(created);
            return true;
        }, cancellationToken);

        if (created is null)
        {
            return SaveSensorClaimResult.AlreadyClaimed;
        }

        logger.LogInformation("Glucose claim {ClaimId} queued (sent when it is filled: {SendWhenFilled})", created.Id, sendWhenFilled);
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

            // What Rubin Medical has (or may have) got is not changed afterwards.
            if (SensorClaimRules.IsSentOrOnItsWay(working.Claims[index].State.Status))
            {
                result = SaveSensorClaimResult.AlreadySent;
                return false;
            }

            result = SaveSensorClaimResult.Saved;
            if (working.Claims[index].Details == cleaned)
            {
                // Nothing changed: a claim that failed is tried again with "Prøv igen", not by saving it again.
                return false;
            }

            // Changed answers are filled in again, also on a claim that was filled. A yes to send it still counts.
            var state = GlucoseClaimStateDto.Queued with { SendWhenFilled = working.Claims[index].State.SendWhenFilled };
            if (await claimRepository.UpdateAsync(id, cleaned, state, cancellationToken) is not { } updated)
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

            // "Udfyld igen" on a filled claim without its PDF fills it again (and sends nothing).
            var claim = working.Claims[index];
            var waiting = claim.State is { Status: GlucoseClaimStatus.Queued, NextAttemptAt: not null };
            if (claim.State.Status != GlucoseClaimStatus.Failed && !waiting && !ClaimFileRules.IsMissingFilledForm(claim, working.Files))
            {
                return false;
            }

            // One that waits for a retry is still sent when it is filled. One that failed is only filled: the family presses »Send« then.
            var state = GlucoseClaimStateDto.Queued with { SendWhenFilled = claim.State.SendWhenFilled };
            if (await claimRepository.SetStateAsync(id, state, cancellationToken) is not { } queued)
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

    public async Task<SendSensorClaimResult> SendClaimAsync(Guid id, bool again = false, CancellationToken cancellationToken = default)
    {
        var result = SendSensorClaimResult.NotFound;
        await WriteAsync(async working =>
        {
            var index = working.Claims.FindIndex(x => x.Id == id);
            if (index < 0)
            {
                return false;
            }

            // Only what the family can see: the filled form with its fields and its PDF. A claim that may have been received is sent again
            // only when the family says so, and two screens that press »Send« send one claim: the second press finds it in the queue.
            var claim = working.Claims[index];
            if (claim.State.Status != (again ? GlucoseClaimStatus.SendUnconfirmed : GlucoseClaimStatus.Filled) ||
                claim.State.FilledFields.Count == 0 || ClaimFileRules.IsMissingFilledForm(claim, working.Files))
            {
                result = SendSensorClaimResult.NotReady;
                return false;
            }

            var state = new GlucoseClaimStateDto
            {
                Status = GlucoseClaimStatus.SendQueued,
                FilledAt = claim.State.FilledAt,
                FilledFields = claim.State.FilledFields,

                // Kept while it is sent again, so a try that fails never hides that an earlier one may have been received.
                SentAt = claim.State.SentAt,
            };
            if (await claimRepository.SetStateAsync(id, state, cancellationToken) is not { } queued)
            {
                working.Claims.RemoveAt(index);
                return true;
            }

            working.Claims[index] = queued;
            result = SendSensorClaimResult.Queued;
            return true;
        }, cancellationToken);

        if (result == SendSensorClaimResult.Queued)
        {
            logger.LogInformation("Glucose claim {ClaimId} is to be sent ({Again})", id, again ? "again" : "first time");
            Wake();
        }

        return result;
    }

    public async Task<GlucoseClaimDto?> RemoveClaimAsync(Guid id, CancellationToken cancellationToken = default)
    {
        GlucoseClaimDto? removed = null;
        await WriteAsync(async working =>
        {
            // One that is being sent stays: its answer is on the way.
            var index = working.Claims.FindIndex(x => x.Id == id);
            if (index < 0 || working.Claims[index].State.Status == GlucoseClaimStatus.Sending)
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

        // A claim removed while it was being filled is filled again. One removed before it was sent is not sent by itself: the family presses »Send«.
        var state = claim.State with { SendWhenFilled = false };
        var restored = claim with
        {
            State = state.Status switch
            {
                GlucoseClaimStatus.Filling => state with { Status = GlucoseClaimStatus.Queued },
                GlucoseClaimStatus.SendQueued => NotSent(state),
                _ => state,
            },
        };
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

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default) =>
        await SendNextAsync(cancellationToken) || await FillNextAsync(cancellationToken);

    // Sends the oldest claim the family has said yes to. The browser works outside the lock.
    private async Task<bool> SendNextAsync(CancellationToken cancellationToken)
    {
        GlucoseClaimDto? taken = null;
        GlucoseClaimProfileDto? profile = null;
        var found = false;
        await WriteAsync(async working =>
        {
            var index = working.Claims.FindIndex(x => x.State.Status == GlucoseClaimStatus.SendQueued);
            if (index < 0)
            {
                return false;
            }

            // Saved before the browser starts: if the app stops from here on, nobody knows whether the claim was received (LoadAsync).
            // Without the member's details the form would send something else than what was filled in.
            found = true;
            var claim = working.Claims[index];
            profile = working.Profiles.GetValueOrDefault(claim.MemberId);
            var ready = ClaimProfileRules.IsReady(profile);
            var state = ready ? claim.State with { Status = GlucoseClaimStatus.Sending } : Outdated;
            if (await claimRepository.SetStateAsync(claim.Id, state, cancellationToken) is not { } marked)
            {
                working.Claims.RemoveAt(index);
                return true;
            }

            working.Claims[index] = marked;
            if (ready)
            {
                taken = marked;
            }
            else
            {
                await DeleteFilesAsync(working, [claim.Id], GlucoseClaimFileKind.FilledForm, cancellationToken);
            }

            return true;
        }, cancellationToken);

        if (taken is null || profile is null)
        {
            return found;
        }

        var outcome = await SendAsync(taken, profile, cancellationToken);

        // The outcome is saved whatever happens, also when the app is stopping: not with its token.
        await WriteAsync(async working =>
        {
            var index = working.Claims.FindIndex(x => x.Id == taken.Id);
            if (index < 0)
            {
                // Removed with the member meanwhile.
                return false;
            }

            // The status first, so a PDF that cannot be saved never makes a sent claim look like one that was not sent.
            working.Claims[index] = await SaveOutcomeAsync(working.Claims[index], outcome.State);
            if (outcome.State.Problem == GlucoseClaimProblem.Outdated)
            {
                await DeleteFilesAsync(working, [taken.Id], GlucoseClaimFileKind.FilledForm, CancellationToken.None);
            }

            await SaveFileAsync(working, taken.Id, GlucoseClaimFileKind.ConfirmedForm, outcome.ConfirmationPdf, clock.Now, CancellationToken.None);
            await SaveFileAsync(working, taken.Id, GlucoseClaimFileKind.Receipt, outcome.ReceiptPdf, clock.Now, CancellationToken.None);
            return true;
        }, CancellationToken.None);
        return true;
    }

    // A claim to fill again, because the form would send something else than what was filled in. The problem follows it to the new filled form.
    private static GlucoseClaimStateDto Outdated { get; } = new() { Problem = GlucoseClaimProblem.Outdated };

    // A claim this try did not send, as it was before: filled, or still unconfirmed when an earlier try may have been received.
    private static GlucoseClaimStateDto NotSent(GlucoseClaimStateDto state) =>
        state with { Status = state.SentAt is null ? GlucoseClaimStatus.Filled : GlucoseClaimStatus.SendUnconfirmed };

    // Sends the claim once and returns its new state: sent, perhaps sent, or not sent and as it was, with the problem. Never tried again by itself.
    private async Task<SendOutcomeState> SendAsync(GlucoseClaimDto claim, GlucoseClaimProfileDto profile, CancellationToken cancellationToken)
    {
        try
        {
            var response = await claimForm.SendAsync(
                SensorClaimMapping.ToFillRequest(profile, claim.Details), SensorClaimMapping.ToApproved(claim.State), cancellationToken);
            var state = SensorClaimMapping.ToState(response, claim.State, clock.Now);
            if (state.Status == GlucoseClaimStatus.Sent)
            {
                logger.LogInformation("Glucose claim {ClaimId} sent (the answer has an id: {HasReference})", claim.Id, state.ReceiptReference is not null);
            }
            else
            {
                logger.LogWarning("Glucose claim {ClaimId} left Family Hub, but nobody knows whether it was received", claim.Id);
            }

            return new SendOutcomeState(state, response.ConfirmationPdf, response.ReceiptPdf);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The app is stopping and nothing was sent (IClaimFormService.SendAsync): it is sent at the next start, as the family asked.
            return new SendOutcomeState(claim.State with { Status = GlucoseClaimStatus.SendQueued }, [], []);
        }
        catch (ClaimFormException ex) when (ex.Problem == ClaimFormProblem.TestMode)
        {
            // Not a failure: filled, checked and deliberately not sent.
            logger.LogInformation("Glucose claim {ClaimId} tested, not sent: the app does not run in production", claim.Id);
            return new SendOutcomeState(NotSent(claim.State) with { Problem = GlucoseClaimProblem.TestMode }, [], []);
        }
        catch (ClaimFormException ex)
        {
            var problem = SensorClaimMapping.ToProblem(ex.Problem);
            logger.LogWarning("Glucose claim {ClaimId} not sent ({Problem})", claim.Id, problem);
            return problem == GlucoseClaimProblem.Outdated
                ? new SendOutcomeState(Outdated, [], [])
                : new SendOutcomeState(NotSent(claim.State) with
                {
                    Problem = problem, ProblemMessage = SensorClaimMapping.Shorten(ex.Message, GlucoseClaim.MaxProblemMessageLength),
                }, [], []);
        }
        catch (Exception ex)
        {
            // Not one of the form's own errors, so it says nothing about whether the claim was received. The message is not logged: it could
            // hold a value from the form.
            logger.LogError("Glucose claim {ClaimId}: the sending failed unexpectedly ({ExceptionType}), nobody knows whether it was received",
                claim.Id, ex.GetType().FullName);
            return new SendOutcomeState(claim.State with { Status = GlucoseClaimStatus.SendUnconfirmed, SentAt = clock.Now }, [], []);
        }
    }

    // Saves what happened to a sent claim. When it cannot be saved, the screens still show it, and a restart makes it unconfirmed.
    private async Task<GlucoseClaimDto> SaveOutcomeAsync(GlucoseClaimDto claim, GlucoseClaimStateDto state)
    {
        try
        {
            return await claimRepository.SetStateAsync(claim.Id, state, CancellationToken.None) ?? claim with { State = state };
        }
        catch (Exception ex)
        {
            logger.LogError("Glucose claim {ClaimId}: the outcome {Status} could not be saved ({ExceptionType})", claim.Id, state.Status, ex.GetType().FullName);
            return claim with { State = state };
        }
    }

    private async Task<bool> FillNextAsync(CancellationToken cancellationToken)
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

            // »Reklamér« was the yes: on to be sent, with exactly the fields that were filled in here.
            if (state.Status == GlucoseClaimStatus.Filled && taken.State.SendWhenFilled)
            {
                state = state with { Status = GlucoseClaimStatus.SendQueued, Problem = null };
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
        if (await SaveFileAsync(working, claim.Id, GlucoseClaimFileKind.FilledForm, pdf, filled.FilledAt ?? clock.Now, cancellationToken))
        {
            return filled;
        }

        return new GlucoseClaimStateDto { Status = GlucoseClaimStatus.Failed, Problem = GlucoseClaimProblem.NotSaved, Attempts = claim.State.Attempts + 1 };
    }

    // Saves a PDF with the claim, replacing an earlier one of the same kind. False when it could not be saved (logged). An empty PDF of a
    // sending is one the browser could not make: nothing to save.
    private async Task<bool> SaveFileAsync(
        Working working, Guid claimId, GlucoseClaimFileKind kind, byte[] pdf, DateTimeOffset madeAt, CancellationToken cancellationToken)
    {
        if (pdf.Length == 0 && kind != GlucoseClaimFileKind.FilledForm)
        {
            return false;
        }

        try
        {
            using var content = new MemoryStream(pdf, writable: false);
            var file = await fileRepository.SaveAsync(new CreateGlucoseClaimFileDto
            {
                ClaimId = claimId,
                Kind = kind,
                OriginalFileName = ClaimFileRules.FileName(kind, madeAt, clock.TimeZone),
                ContentType = ClaimFileRules.PdfContentType,
            }, content, cancellationToken);
            working.Files.RemoveAll(x => x.ClaimId == claimId && x.Kind == kind);
            working.Files.Add(file);
            logger.LogInformation("Glucose claim {ClaimId}: {Kind} is saved as a PDF ({SizeBytes} bytes)", claimId, kind, file.SizeBytes);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's message is not logged: it could name a path. The PDF is persisted nowhere else.
            logger.LogWarning("Glucose claim {ClaimId}: {Kind} could not be saved as a PDF ({ExceptionType})", claimId, kind, ex.GetType().FullName);
            return false;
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

    // Fills the form (sends nothing) and returns the claim's new state – filled with what the form would send, a retry later, or
    // failed – and the filled form as a PDF.
    private async Task<FillOutcome> FillAsync(GlucoseClaimDto claim, GlucoseClaimProfileDto profile, CancellationToken cancellationToken)
    {
        try
        {
            var response = await claimForm.FillAsync(SensorClaimMapping.ToFillRequest(profile, claim.Details), cancellationToken);
            var fields = SensorClaimMapping.ToFields(response);
            logger.LogInformation("Glucose claim {ClaimId} filled, not sent ({FieldCount} fields)", claim.Id, fields.Count);
            return new FillOutcome(new GlucoseClaimStateDto
            {
                Status = GlucoseClaimStatus.Filled,
                FilledAt = clock.Now,
                FilledFields = fields,

                // Filled again because it was outdated when it should be sent: the family sees why it was not.
                Problem = claim.State.Problem == GlucoseClaimProblem.Outdated ? GlucoseClaimProblem.Outdated : null,
            }, response.Pdf);
        }
        catch (ClaimFormException ex)
        {
            var problem = SensorClaimMapping.ToProblem(ex.Problem);
            var attempts = claim.State.Attempts + 1;
            var message = SensorClaimMapping.Shorten(ex.Message, GlucoseClaim.MaxProblemMessageLength);
            if (SensorClaimRules.IsTemporary(problem) && attempts < SensorClaimRules.MaxAttempts)
            {
                var nextAttempt = clock.Now + SensorClaimRules.RetryAfter;
                logger.LogWarning("Glucose claim {ClaimId} not filled ({Problem}), attempt {Attempt} of {MaxAttempts}, retry at {NextAttemptAt}",
                    claim.Id, problem, attempts, SensorClaimRules.MaxAttempts, nextAttempt);
                return new FillOutcome(new GlucoseClaimStateDto
                {
                    Status = GlucoseClaimStatus.Queued, SendWhenFilled = claim.State.SendWhenFilled, Problem = problem, ProblemMessage = message,
                    Attempts = attempts, NextAttemptAt = nextAttempt,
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

    private sealed record SendOutcomeState(GlucoseClaimStateDto State, byte[] ConfirmationPdf, byte[] ReceiptPdf);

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
