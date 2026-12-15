using web.Services.RecipeBook.Interfaces;

namespace web.Services.RecipeBook;

/// <summary>The <c>RecipeBook</c> section, read on every call, so a new key works without a restart.</summary>
public class RecipeBookConfigurationProvider(IConfiguration configuration) : IRecipeBookConfigurationProvider
{
    public const string Section = "RecipeBook";
    public const int DefaultRequestTimeoutSeconds = 20;

    public Task<RecipeBookSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var section = configuration.GetSection(Section);
        var settings = new RecipeBookSettings
        {
            BaseUrl = section["BaseUrl"]?.Trim() ?? string.Empty,
            ApiKey = section["ApiKey"]?.Trim() ?? string.Empty,
            RequestTimeoutSeconds = int.TryParse(section["RequestTimeoutSeconds"], out var timeout) && timeout > 0 ? timeout : DefaultRequestTimeoutSeconds,
        };

        return Task.FromResult(settings);
    }
}
