namespace web.Services.Google.Interfaces;

public interface IGoogleConfigurationProvider
{
    Task<GoogleSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default);
}
