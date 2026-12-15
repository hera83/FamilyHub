using web.Services.Print.Dtos.Health;

namespace web.Services.Print;

// The health check (GET /Health).
public partial class PrintService
{
    public Task<HealthResponseDto> GetHealthAsync(CancellationToken cancellationToken = default) =>
        SendAsync<HealthResponseDto>(HttpMethod.Get, "Health", null, Call.Health, cancellationToken);
}
