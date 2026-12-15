using web.Services.Dexcom.Dtos.Follow;

namespace web.Services.Dexcom;

// The followers on a member's Dexcom account (/api/Follow/*), with the family's key.
public partial class DexcomService
{
    public Task<List<GetFollowersFollowResponseDto>> GetFollowersFollowAsync(Guid familyMemberId, CancellationToken cancellationToken = default) =>
        SendAsync<List<GetFollowersFollowResponseDto>>(HttpMethod.Get, $"api/Follow/GetFollowers/{familyMemberId}", null, DexcomKey.Family, cancellationToken);

    public Task<InviteFollowResponseDto> InviteFollowAsync(Guid familyMemberId, InviteFollowRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<InviteFollowResponseDto>(HttpMethod.Post, $"api/Follow/Invite/{familyMemberId}", request, DexcomKey.Family, cancellationToken);

    public Task DeleteFollowAsync(Guid familyMemberId, Guid contactId, CancellationToken cancellationToken = default) =>
        SendWithoutAnswerAsync(HttpMethod.Delete, $"api/Follow/Delete/{familyMemberId}/{contactId}", DexcomKey.Family, cancellationToken);
}
