using web.Services.Print.Interfaces;

namespace web.Services.Print;

/// <summary>The <c>Print</c> section, read on every call, so a new key works without a restart.</summary>
public class PrintConfigurationProvider(IConfiguration configuration) : IPrintConfigurationProvider
{
    public const string Section = "Print";
    public const int DefaultRequestTimeoutSeconds = 20;

    public Task<PrintSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var section = configuration.GetSection(Section);
        var settings = new PrintSettings
        {
            BaseUrl = section["BaseUrl"]?.Trim() ?? string.Empty,
            ApiKey = section["ApiKey"]?.Trim() ?? string.Empty,

            // A wrong value stops the app at start (Program.cs), so here it can only be empty or a valid id.
            PrinterId = PrintSettings.TryParsePrinterId(section["PrinterId"], out var printerId) ? printerId : null,
            RequestTimeoutSeconds = int.TryParse(section["RequestTimeoutSeconds"], out var timeout) && timeout > 0 ? timeout : DefaultRequestTimeoutSeconds,
        };

        return Task.FromResult(settings);
    }
}
