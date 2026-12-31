using web.Repositories.GlucoseClaims.Dtos;

namespace web.Repositories.GlucoseClaims.Interfaces;

public interface IGlucoseClaimRepository
{
    /// <summary>Every claim, oldest first.</summary>
    Task<List<GlucoseClaimDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a new claim in the queue (<see cref="GlucoseClaimStateDto.Queued"/>, to be sent by itself when it is filled or not:
    /// <see cref="GlucoseClaimStateDto.SendWhenFilled"/>) and returns it with its id and time. Throws <see cref="ArgumentException"/> when a required field (LOT, holdbarhed, the dates, the placement or the fault) is missing.
    /// </summary>
    Task<GlucoseClaimDto> CreateAsync(
        Guid memberId, Guid? changeId, GlucoseClaimDetailsDto details, bool sendWhenFilled = false, CancellationToken cancellationToken = default);

    /// <summary>Saves what the family filled in and the claim's state in one save. Null when the claim does not exist.</summary>
    Task<GlucoseClaimDto?> UpdateAsync(Guid id, GlucoseClaimDetailsDto details, GlucoseClaimStateDto state, CancellationToken cancellationToken = default);

    /// <summary>Saves the claim's state (status, sent by itself or not, problem, retries, what the form would send). Null when the claim does not exist.</summary>
    Task<GlucoseClaimDto?> SetStateAsync(Guid id, GlucoseClaimStateDto state, CancellationToken cancellationToken = default);

    /// <summary>Deletes the claim. False when there was no such row.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Puts a deleted claim back with its id and time (undo). Nothing happens when it is still there.</summary>
    Task RestoreAsync(GlucoseClaimDto claim, CancellationToken cancellationToken = default);

    /// <summary>Deletes every claim of the member (the member is removed). Returns how many there were.</summary>
    Task<int> DeleteForMemberAsync(Guid memberId, CancellationToken cancellationToken = default);
}
