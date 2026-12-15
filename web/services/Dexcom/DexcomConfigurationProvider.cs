using web.Services.Dexcom.Interfaces;

namespace web.Services.Dexcom;

/// <summary>The <c>Dexcom</c> section, read on every call, so a new key works without a restart.</summary>
public class DexcomConfigurationProvider(IConfiguration configuration) : IDexcomConfigurationProvider
{
    public const string Section = "Dexcom";
    public const int DefaultRequestTimeoutSeconds = 15;

    public Task<DexcomSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var section = configuration.GetSection(Section);
        var settings = new DexcomSettings
        {
            BaseUrl = section["BaseUrl"]?.Trim() ?? string.Empty,
            ApiKey = section["ApiKey"]?.Trim() ?? string.Empty,
            MasterKey = section["MasterKey"]?.Trim() ?? string.Empty,
            MemberName = section["MemberName"]?.Trim() ?? string.Empty,
            RequestTimeoutSeconds = int.TryParse(section["RequestTimeoutSeconds"], out var timeout) && timeout > 0 ? timeout : DefaultRequestTimeoutSeconds,
        };

        return Task.FromResult(settings);
    }
}
