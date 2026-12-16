using System.Globalization;
using web.Services.Dexcom.Dtos.Family;

namespace web.Services.Dexcom;

// The family's members and their readings (/api/Family/*), with the family's key.
public partial class DexcomService
{
    /// <summary>
    /// <c>Create</c> logs in at Dexcom and fetches the last day of readings before it answers, so it gets three times
    /// <c>Dexcom:RequestTimeoutSeconds</c> (45 seconds by default). A timeout could otherwise leave a member created behind a failed call.
    /// </summary>
    internal const int CreateTimeoutFactor = 3;

    public Task<List<GetAllFamilyResponseDto>> GetAllFamilyAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<GetAllFamilyResponseDto>>(HttpMethod.Get, "api/Family/GetAll", null, DexcomKey.Family, cancellationToken);

    public Task<GetByIdFamilyResponseDto> GetByIdFamilyAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<GetByIdFamilyResponseDto>(HttpMethod.Get, $"api/Family/GetById/{id}", null, DexcomKey.Family, cancellationToken);

    public Task<CreateFamilyResponseDto> CreateFamilyAsync(CreateFamilyRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<CreateFamilyResponseDto>(HttpMethod.Post, "api/Family/Create", request, DexcomKey.Family, cancellationToken, CreateTimeoutFactor);

    public Task<UpdateFamilyResponseDto> UpdateFamilyAsync(Guid id, UpdateFamilyRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<UpdateFamilyResponseDto>(HttpMethod.Put, $"api/Family/Update/{id}", request, DexcomKey.Family, cancellationToken);

    public Task<UpdateLoginFamilyResponseDto> UpdateLoginFamilyAsync(Guid id, UpdateLoginFamilyRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<UpdateLoginFamilyResponseDto>(HttpMethod.Put, $"api/Family/UpdateLogin/{id}", request, DexcomKey.Family, cancellationToken);

    public Task DeleteFamilyAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendWithoutAnswerAsync(HttpMethod.Delete, $"api/Family/Delete/{id}", DexcomKey.Family, cancellationToken);

    public Task<GetValuesFamilyResponseDto> GetValuesFamilyAsync(Guid id, GetValuesFamilyRequestDto request, CancellationToken cancellationToken = default)
    {
        EnsurePeriod(request.FromUtc, request.ToUtc);
        var query = ToQueryString(
            ("FromUtc", request.FromUtc is { } from ? ToQueryTime(from) : null),
            ("ToUtc", request.ToUtc is { } to ? ToQueryTime(to) : null));
        return SendAsync<GetValuesFamilyResponseDto>(HttpMethod.Get, $"api/Family/GetValues/{id}{query}", null, DexcomKey.Family, cancellationToken);
    }

    public Task<GetStatisticsFamilyResponseDto> GetStatisticsFamilyAsync(Guid id, GetStatisticsFamilyRequestDto request, CancellationToken cancellationToken = default)
    {
        EnsurePeriod(request.FromUtc, request.ToUtc);
        var query = ToQueryString(
            ("FromUtc", request.FromUtc is { } from ? ToQueryTime(from) : null),
            ("ToUtc", request.ToUtc is { } to ? ToQueryTime(to) : null),
            ("Low", request.Low?.ToString(CultureInfo.InvariantCulture)),
            ("High", request.High?.ToString(CultureInfo.InvariantCulture)));
        return SendAsync<GetStatisticsFamilyResponseDto>(HttpMethod.Get, $"api/Family/GetStatistics/{id}{query}", null, DexcomKey.Family, cancellationToken);
    }
}
