using web.Services.ClaimForm.Dtos.Fill;
using web.Services.ClaimForm.Dtos.Send;

namespace web.Services.ClaimForm.Interfaces;

/// <summary>Rubin Medical's claim form (Lime Forms) for Dexcom G7 sensors, filled in a browser without a screen.</summary>
public interface IClaimFormService
{
    /// <summary>
    /// Opens the form, fills every field from <paramref name="request"/>, checks that the form accepts them and returns the fields
    /// the form would send and the filled page as a PDF. Never sends: no button is pressed, and every request that is not GET/HEAD/OPTIONS is stopped.
    /// Throws <see cref="ClaimFormException"/>.
    /// </summary>
    Task<FillResponseDto> FillAsync(FillRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether <see cref="SendAsync"/> really sends: only in the environment Production, or when the form is on this computer (the local
    /// copy for demo runs and tests). Otherwise it always ends with <see cref="ClaimFormProblem.TestMode"/>.
    /// </summary>
    bool SendsForReal { get; }

    /// <summary>
    /// Fills the form as <see cref="FillAsync"/> does, goes on with »Næste« and presses »Send« once: the claim is sent to Rubin Medical, and
    /// that cannot be undone. Only sent when the form would send exactly <paramref name="approved"/> (the fields the family has seen from
    /// <see cref="FillAsync"/>), otherwise <see cref="ClaimFormProblem.Outdated"/>.
    /// Outside production neither button is pressed (<see cref="SendsForReal"/>).
    /// Throws <see cref="ClaimFormException"/> (or a cancellation) only when nothing was sent, or the server refused it. After the claim has left the
    /// page it always returns: <see cref="SendOutcome.Sent"/>, or <see cref="SendOutcome.Unconfirmed"/> when nobody knows whether it was received.
    /// </summary>
    Task<SendResponseDto> SendAsync(FillRequestDto request, IReadOnlyList<FilledFieldDto> approved, CancellationToken cancellationToken = default);
}
