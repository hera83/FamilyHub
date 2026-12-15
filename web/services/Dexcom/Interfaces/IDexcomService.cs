using web.Services.Dexcom.Dtos.Family;
using web.Services.Dexcom.Dtos.Follow;
using web.Services.Dexcom.Dtos.Health;
using web.Services.Dexcom.Dtos.Keys;
using web.Services.Dexcom.Dtos.Logs;

namespace web.Services.Dexcom.Interfaces;

/// <summary>
/// The family's own API in front of Dexcom (Dexcom v2), one method per endpoint. <c>Family</c> and <c>Follow</c> send the family's key
/// (<c>Dexcom:ApiKey</c>), <c>Keys</c> and <c>Logs</c> the master key (<c>Dexcom:MasterKey</c>) and <c>Health</c> no key.
/// Throws <see cref="DexcomException"/>.
/// </summary>
public interface IDexcomService
{
    /// <summary>The family's key and the address are set (<c>Dexcom:ApiKey</c>, <c>Dexcom:BaseUrl</c>): readings can be fetched.</summary>
    Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default);

    /// <summary>The member chosen in <c>Dexcom:MemberName</c>, or null for the only member.</summary>
    Task<string?> GetConfiguredMemberNameAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/Family/GetAll</c>: every member of the family.</summary>
    Task<List<GetAllFamilyResponseDto>> GetAllFamilyAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/Family/GetById/{id}</c>: one member. 404 if it does not exist.</summary>
    Task<GetByIdFamilyResponseDto> GetByIdFamilyAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary><c>POST /api/Family/Create</c>: a new member with a Dexcom login, which the API checks at Dexcom. 409 if the name is taken.</summary>
    Task<CreateFamilyResponseDto> CreateFamilyAsync(CreateFamilyRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>PUT /api/Family/Update/{id}</c>: a new name. 404 or 409.</summary>
    Task<UpdateFamilyResponseDto> UpdateFamilyAsync(Guid id, UpdateFamilyRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>PUT /api/Family/UpdateLogin/{id}</c>: a new Dexcom login. A passive member becomes active again.</summary>
    Task<UpdateLoginFamilyResponseDto> UpdateLoginFamilyAsync(Guid id, UpdateLoginFamilyRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>DELETE /api/Family/Delete/{id}</c>: removes the member and its stored readings. Permanent.</summary>
    Task DeleteFamilyAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/Family/GetValues/{id}</c>: the member's readings in the period, oldest first. A period that ends before it begins is not sent.</summary>
    Task<GetValuesFamilyResponseDto> GetValuesFamilyAsync(Guid id, GetValuesFamilyRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/Family/GetStatistics/{id}</c>: time in range, average, GMI and more for the period.</summary>
    Task<GetStatisticsFamilyResponseDto> GetStatisticsFamilyAsync(Guid id, GetStatisticsFamilyRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/Follow/GetFollowers/{familyMemberId}</c>: the followers and invitations on the member's Dexcom account.</summary>
    Task<List<GetFollowersFollowResponseDto>> GetFollowersFollowAsync(Guid familyMemberId, CancellationToken cancellationToken = default);

    /// <summary><c>POST /api/Follow/Invite/{familyMemberId}</c>: Dexcom e-mails an invitation at once. Never retried automatically.</summary>
    Task<InviteFollowResponseDto> InviteFollowAsync(Guid familyMemberId, InviteFollowRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>DELETE /api/Follow/Delete/{familyMemberId}/{contactId}</c>: removes a follower or an invitation. Permanent.</summary>
    Task DeleteFollowAsync(Guid familyMemberId, Guid contactId, CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/Health/Get</c>: whether the API is running. Needs only <c>Dexcom:BaseUrl</c>.</summary>
    Task<GetHealthResponseDto> GetHealthAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/Keys/GetAll</c>: every key. Master key.</summary>
    Task<List<GetAllKeysResponseDto>> GetAllKeysAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/Keys/GetById/{id}</c>: one key. Master key.</summary>
    Task<GetByIdKeysResponseDto> GetByIdKeysAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary><c>POST /api/Keys/Create</c>: a new standard key (a new family). The raw key is only in this answer. Master key.</summary>
    Task<CreateKeysResponseDto> CreateKeysAsync(CreateKeysRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>PUT /api/Keys/Update/{id}</c>: overwrites every field. Master key.</summary>
    Task<UpdateKeysResponseDto> UpdateKeysAsync(Guid id, UpdateKeysRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>DELETE /api/Keys/Delete/{id}</c>: the key stops working at once. Master key.</summary>
    Task DeleteKeysAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary><c>POST /api/Keys/Rollover/{id}</c>: a new raw value, only in this answer; the old one stops working at once. Master key.</summary>
    Task<RolloverKeysResponseDto> RolloverKeysAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/Logs/Search</c>: one page of the API's log, newest first. Master key.</summary>
    Task<SearchLogsResponseDto> SearchLogsAsync(SearchLogsRequestDto request, CancellationToken cancellationToken = default);
}
