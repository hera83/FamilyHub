using web.Managers.GlucoseClaims.Dtos;
using web.Repositories.GlucoseClaimProfiles.Dtos;

namespace web.Managers.GlucoseClaims.Interfaces;

/// <summary>
/// Claims for sensors that do not last their days, for every screen (singleton). For now each member's details for the claim form
/// (the pump user, contact details, address, the pump's serial number and the clinic), written once on Dexcom-indstillinger; the
/// claim itself comes later. Every row is kept in memory and read from app.db at start-up. Personal data: never logged, and
/// nothing here goes to the glucose API. The rules (cleaning, errors, what is missing) are in <c>Rules/ClaimProfileRules</c>.
/// </summary>
public interface IGlucoseClaimManager
{
    /// <summary>Raised after a member's details changed. May come from any thread: use <c>InvokeAsync</c>.</summary>
    event Action? Changed;

    /// <summary>Reads every member's details from app.db. Called once at start-up.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>The member's details for a claim, or null when none are saved.</summary>
    GlucoseClaimProfileDto? GetProfile(Guid memberId);

    /// <summary>
    /// Saves the member's details, cleaned (<c>ClaimProfileRules.Clean</c>), for the member <paramref name="memberId"/> whatever
    /// <c>MemberId</c> the details have. A field that is filled in but not valid gives <see cref="SaveClaimProfileResult.Invalid"/>
    /// and nothing is saved. Every field empty deletes the member's details.
    /// </summary>
    Task<SaveClaimProfileResult> SaveProfileAsync(Guid memberId, GlucoseClaimProfileDto profile, CancellationToken cancellationToken = default);

    /// <summary>Forgets the details of a member that is removed from the glucose API.</summary>
    Task RemoveMemberAsync(Guid memberId, CancellationToken cancellationToken = default);
}
