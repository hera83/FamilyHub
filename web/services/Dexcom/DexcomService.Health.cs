using web.Services.Dexcom.Dtos.Health;

namespace web.Services.Dexcom;

// The health check (/api/Health/Get), without a key.
public partial class DexcomService
{
    public Task<GetHealthResponseDto> GetHealthAsync(CancellationToken cancellationToken = default) =>
        SendAsync<GetHealthResponseDto>(HttpMethod.Get, "api/Health/Get", null, DexcomKey.None, cancellationToken);
}
