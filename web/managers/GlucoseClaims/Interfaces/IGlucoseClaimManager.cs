using web.Managers.GlucoseClaims.Dtos;
using web.Repositories.GlucoseClaimFiles.Dtos;
using web.Repositories.GlucoseClaimProfiles.Dtos;
using web.Repositories.GlucoseClaims.Dtos;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Managers.GlucoseClaims.Interfaces;

/// <summary>
/// Claims for sensors that do not last their days, for every screen (singleton): each member's details for the claim form (written
/// once on Dexcom-indstillinger) and the claims themselves ("Reklamér" at "Skiftet"), which are also the family's list of claims.
/// A claim is saved in the queue, and <c>GlucoseClaimWorker</c> fills the claim form with it (<see cref="ProcessNextAsync"/>) when the
/// member's details are ready. It is sent only when the family has said so, once: with "Reklamér" (<see cref="CreateClaimAsync"/>, sent by
/// itself when it is filled) or with "Send" on a filled claim (<see cref="SendClaimAsync"/>). The claim keeps the form's answer.
/// Every row is kept in memory and read from app.db at start-up. Personal data: only ids, statuses and counts are logged, and nothing
/// here goes to the glucose API. The rules are in <c>Rules/ClaimProfileRules</c> (the details) and <c>Rules/SensorClaimRules</c> (a claim).
/// </summary>
public interface IGlucoseClaimManager
{
    /// <summary>Raised after the details or a claim changed (also when the job fills one). May come from any thread: use <c>InvokeAsync</c>.</summary>
    event Action? Changed;

    /// <summary>
    /// Whether »Reklamér« and »Send« really send to Rubin Medical (only in production, <c>IClaimFormService.SendsForReal</c>). Otherwise it runs the same way
    /// and ends as »Testet, ikke sendt«, and the screens say so before it is pressed.
    /// </summary>
    bool SendsForReal { get; }

    /// <summary>Reads every member's details and every claim from app.db, and puts claims that were being filled back in the queue. One that was being sent is unconfirmed. Called once at start-up.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>The member's details for a claim, or null when none are saved.</summary>
    GlucoseClaimProfileDto? GetProfile(Guid memberId);

    /// <summary>Everything a claim needs of the member's details is filled in and valid. Until then the member's claims wait.</summary>
    bool IsProfileReady(Guid memberId);

    /// <summary>
    /// Saves the member's details, cleaned (<c>ClaimProfileRules.Clean</c>), for the member <paramref name="memberId"/> whatever
    /// <c>MemberId</c> the details have. A field that is filled in but not valid gives <see cref="SaveClaimProfileResult.Invalid"/>
    /// and nothing is saved. Every field empty deletes the member's details. Wakes the job when claims waited for the details.
    /// </summary>
    Task<SaveClaimProfileResult> SaveProfileAsync(Guid memberId, GlucoseClaimProfileDto profile, CancellationToken cancellationToken = default);

    /// <summary>The member's claims, newest first.</summary>
    IReadOnlyList<GlucoseClaimDto> GetClaims(Guid memberId);

    /// <summary>One claim, or null when it does not exist.</summary>
    GlucoseClaimDto? GetClaim(Guid id);

    /// <summary>The latest claim over the sensor put in with that change, or null.</summary>
    GlucoseClaimDto? FindClaimForChange(Guid changeId);

    /// <summary>
    /// The latest claim over the member's sensor in use (<paramref name="sensor"/>), or null: "Skiftet" asks it, so a sensor that is claimed
    /// already is not offered a claim again.
    /// </summary>
    Task<GlucoseClaimDto?> FindClaimForSensorAsync(GlucoseDeviceDto sensor, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the claim is over the sensor its member has in now. False when a new sensor is registered since: then there is nothing to
    /// change after "Send".
    /// </summary>
    Task<bool> IsForCurrentSensorAsync(GlucoseClaimDto claim, CancellationToken cancellationToken = default);

    /// <summary>The claim's files (PDFs), in the order they are made: the filled form, and after a sending the confirmed answers and the receipt. Empty when it has none.</summary>
    IReadOnlyList<GlucoseClaimFileDto> GetFiles(Guid claimId);

    /// <summary>One file, or null when it does not exist.</summary>
    GlucoseClaimFileDto? GetFile(Guid id);

    /// <summary>
    /// A new claim over the member's sensor in use (<paramref name="sensor"/>, with a registered change): the change it was put in with
    /// and what is known already (the box, the day it was put in and today as the day it failed). Saves nothing.
    /// </summary>
    Task<PreparedSensorClaim> PrepareAsync(GlucoseDeviceDto sensor, CancellationToken cancellationToken = default);

    /// <summary>
    /// "Reklamér": saves a new claim, cleaned (<c>SensorClaimRules.Clean</c>), in the queue and wakes the job. A field that is missing or not
    /// valid (<c>SensorClaimRules.Errors</c>) gives <see cref="SaveSensorClaimResult.Invalid"/>, and a sensor (<paramref name="changeId"/>)
    /// that is claimed already gives <see cref="SaveSensorClaimResult.AlreadyClaimed"/>: nothing is saved.
    /// With <paramref name="sendWhenFilled"/> the family has said yes to send it: it goes on to Rubin Medical by itself when the form is
    /// filled, also after a restart, a retry or waiting for the member's details, and that cannot be undone. A claim that fails, or that is
    /// not sent, loses the yes and waits for "Send". Without it the claim is only filled.
    /// </summary>
    Task<SaveSensorClaimResult> CreateClaimAsync(
        Guid memberId, Guid? changeId, GlucoseClaimDetailsDto details, bool sendWhenFilled = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves changed answers ("Ret"): the claim is filled again from the start (also one that was filled), and is still sent by itself if it
    /// was going to be. Unchanged answers write nothing. <see cref="SaveSensorClaimResult.Invalid"/> as for a new claim, <see cref="SaveSensorClaimResult.NotFound"/> when it is gone and
    /// <see cref="SaveSensorClaimResult.AlreadySent"/> when it is sent or on its way.
    /// </summary>
    Task<SaveSensorClaimResult> UpdateClaimAsync(Guid id, GlucoseClaimDetailsDto details, CancellationToken cancellationToken = default);

    /// <summary>
    /// "Prøv igen": a claim that failed, or waits for a retry, goes in the queue again now. One that waited is still sent by itself if it was
    /// going to be, and one that failed is only filled. Also "Udfyld igen" on a filled claim without
    /// its PDF (<c>ClaimFileRules.IsMissingFilledForm</c>). False when there is nothing to retry.
    /// </summary>
    Task<bool> RetryAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// "Send": the family has seen the filled form and says yes. The job sends the claim to Rubin Medical once, and that cannot be undone. Only a
    /// filled claim with its PDF. One that may have been received already (<c>SendUnconfirmed</c>) is sent again only with
    /// <paramref name="again"/>, when the family says so. The outcome comes with <see cref="Changed"/>: sent with the form's answer, perhaps sent,
    /// not sent with the problem (it is never tried again by itself), or filled again when the details have changed since.
    /// </summary>
    Task<SendSensorClaimResult> SendClaimAsync(Guid id, bool again = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a claim. Returns it, so the screen can undo it with <see cref="RestoreClaimAsync"/>, or null when it was gone or is being sent
    /// right now. Removing it takes nothing back from Rubin Medical. Its files
    /// stay for <c>ClaimFileRules.KeptAfterRemoval</c>, so the undo gets them back, and <see cref="CleanUpAsync"/> deletes them afterwards.
    /// </summary>
    Task<GlucoseClaimDto?> RemoveClaimAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Puts a removed claim back as it was (undo). One that was being filled goes in the queue again. It is never sent by itself: one that was
    /// going to be is filled and waits for "Send".
    /// </summary>
    Task RestoreClaimAsync(GlucoseClaimDto claim, CancellationToken cancellationToken = default);

    /// <summary>Forgets the details and every claim of a member that is removed from the glucose API, and deletes their files at once.</summary>
    Task RemoveMemberAsync(Guid memberId, CancellationToken cancellationToken = default);

    /// <summary>Deletes the files of claims that were removed more than <c>ClaimFileRules.KeptAfterRemoval</c> ago (the job calls it).</summary>
    Task CleanUpAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns when a claim may be ready for the job: a new, changed, retried or restored claim, one to send, or details that were saved.</summary>
    Task WaitForClaimsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The job's work: sends the oldest filled claim the family has said yes to, if there is one. Otherwise takes the oldest claim in the queue
    /// that is due and whose member's details are ready, fills the claim form with it (sends nothing) and saves the outcome with what the form
    /// would send and the filled form as a PDF: »Udfyldt, ikke sendt«, or ready to be sent next when "Reklamér" was the yes. Or a retry in 30
    /// minutes when the form could not be reached, was too slow or the browser was missing (at most 5 times in a row), or failed with the
    /// reason. False when there was nothing to do.
    /// </summary>
    Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default);
}
