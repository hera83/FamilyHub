using System.Text.Json;
using web.Services.Google.Interfaces;

namespace web.Services.Google;

/// <summary>
/// The OAuth client from <c>Google:ClientId</c> and <c>Google:ClientSecret</c> (the server's .env), or else from the JSON file
/// Google Cloud downloads, in <c>Google:KeyFile</c> (relative to the content root, used in development). Read on every call,
/// so a new key file works without a restart. The file is only parsed again when it changes.
/// </summary>
public class GoogleConfigurationProvider(
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<GoogleConfigurationProvider> logger) : IGoogleConfigurationProvider
{
    public const string Section = "Google";
    public const int DefaultRequestTimeoutSeconds = 30;

    private readonly Lock gate = new();
    private string? cachedPath;
    private DateTime cachedWriteTime;
    private (string ClientId, string ClientSecret)? cachedFromFile;

    public Task<GoogleSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var section = configuration.GetSection(Section);
        var settings = new GoogleSettings
        {
            RequestTimeoutSeconds = int.TryParse(section["RequestTimeoutSeconds"], out var timeout) && timeout > 0 ? timeout : DefaultRequestTimeoutSeconds,
        };

        if (section["ClientId"] is { Length: > 0 } id && section["ClientSecret"] is { Length: > 0 } secret)
        {
            settings.ClientId = id.Trim();
            settings.ClientSecret = secret.Trim();
        }
        else if (section["KeyFile"] is { Length: > 0 } keyFile && ReadKeyFile(Path.GetFullPath(keyFile, environment.ContentRootPath)) is { } fromFile)
        {
            settings.ClientId = fromFile.ClientId;
            settings.ClientSecret = fromFile.ClientSecret;
        }

        return Task.FromResult(settings);
    }

    private (string ClientId, string ClientSecret)? ReadKeyFile(string path)
    {
        var file = new FileInfo(path);
        if (!file.Exists)
        {
            return null;
        }

        lock (gate)
        {
            if (file.FullName == cachedPath && file.LastWriteTimeUtc == cachedWriteTime)
            {
                return cachedFromFile;
            }

            cachedPath = file.FullName;
            cachedWriteTime = file.LastWriteTimeUtc;
            try
            {
                cachedFromFile = Parse(File.ReadAllText(file.FullName));
                if (cachedFromFile is null)
                {
                    logger.LogWarning("The Google key file in Google:KeyFile has no client_id and client_secret");
                }
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                // The file's content is never logged: it holds the client secret.
                logger.LogWarning("Could not read the Google key file in Google:KeyFile ({ExceptionType})", ex.GetType().Name);
                cachedFromFile = null;
            }

            return cachedFromFile;
        }
    }

    /// <summary>
    /// Accepts the file exactly as Google Cloud downloads it (<c>{"installed": {...}}</c> or <c>{"web": {...}}</c>)
    /// or a flat <c>{"client_id": "...", "client_secret": "..."}</c>.
    /// </summary>
    internal static (string ClientId, string ClientSecret)? Parse(string json)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        var root = document.RootElement;
        foreach (var wrapper in new[] { "installed", "web" })
        {
            if (root.TryGetProperty(wrapper, out var inner) && inner.ValueKind == JsonValueKind.Object)
            {
                root = inner;
                break;
            }
        }

        var id = root.TryGetProperty("client_id", out var idElement) ? idElement.GetString() : null;
        var secret = root.TryGetProperty("client_secret", out var secretElement) ? secretElement.GetString() : null;
        return string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(secret) ? null : (id.Trim(), secret.Trim());
    }
}
