using web.Services.ClaimForm.Dtos.Fill;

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
}
