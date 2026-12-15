using web.Services.Dexcom.Dtos.Keys;

namespace web.Services.Dexcom;

// The API's keys (/api/Keys/*), with the master key. A standard key is a family.
public partial class DexcomService
{
    public Task<List<GetAllKeysResponseDto>> GetAllKeysAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<GetAllKeysResponseDto>>(HttpMethod.Get, "api/Keys/GetAll", null, DexcomKey.Master, cancellationToken);

    public Task<GetByIdKeysResponseDto> GetByIdKeysAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<GetByIdKeysResponseDto>(HttpMethod.Get, $"api/Keys/GetById/{id}", null, DexcomKey.Master, cancellationToken);

    public Task<CreateKeysResponseDto> CreateKeysAsync(CreateKeysRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<CreateKeysResponseDto>(HttpMethod.Post, "api/Keys/Create", request, DexcomKey.Master, cancellationToken);

    public Task<UpdateKeysResponseDto> UpdateKeysAsync(Guid id, UpdateKeysRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<UpdateKeysResponseDto>(HttpMethod.Put, $"api/Keys/Update/{id}", request, DexcomKey.Master, cancellationToken);

    public Task DeleteKeysAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendWithoutAnswerAsync(HttpMethod.Delete, $"api/Keys/Delete/{id}", DexcomKey.Master, cancellationToken);

    public Task<RolloverKeysResponseDto> RolloverKeysAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<RolloverKeysResponseDto>(HttpMethod.Post, $"api/Keys/Rollover/{id}", null, DexcomKey.Master, cancellationToken);
}
