using web.Services.Mambeno.Interfaces;

namespace web.Services.Mambeno;

/// <summary>The <c>Mambeno</c> section, read on every call, so a new key works without a restart.</summary>
public class MambenoConfigurationProvider(IConfiguration configuration) : IMambenoConfigurationProvider
{
    public const string Section = "Mambeno";
    public const int DefaultRequestTimeoutSeconds = 20;

    public Task<MambenoSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var section = configuration.GetSection(Section);
        var settings = new MambenoSettings
        {
            BaseUrl = section["BaseUrl"]?.Trim() ?? string.Empty,
            ApiKey = section["ApiKey"]?.Trim() ?? string.Empty,
            RequestTimeoutSeconds = int.TryParse(section["RequestTimeoutSeconds"], out var timeout) && timeout > 0 ? timeout : DefaultRequestTimeoutSeconds,
        };

        return Task.FromResult(settings);
    }
}
