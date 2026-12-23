using web.Repositories.GlucoseClaimProfiles.Dtos;

namespace web.Repositories.GlucoseClaimProfiles.Interfaces;

public interface IGlucoseClaimProfileRepository
{
    /// <summary>Every member's details for a claim, by member.</summary>
    Task<List<GlucoseClaimProfileDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves the member's details: updates the member's row, or creates it. Saves exactly what it is given.</summary>
    Task SaveAsync(GlucoseClaimProfileDto profile, CancellationToken cancellationToken = default);

    /// <summary>Deletes the member's details. False when there was no row.</summary>
    Task<bool> DeleteAsync(Guid memberId, CancellationToken cancellationToken = default);
}
