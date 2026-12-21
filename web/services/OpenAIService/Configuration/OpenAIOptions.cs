namespace web.Services.OpenAIService.Configuration;

public sealed class OpenAIOptions
{
    public const string SectionName = "OpenAI";
    public string Url { get; set; } = "";
    public string? ApiKey { get; set; }
    public string Model { get; set; } = "";
    public string? EmbeddingModel { get; set; }
    public string? ImageModel { get; set; }
    public string? SpeechModel { get; set; }
    public string? TranscriptionModel { get; set; }
    public string? TranslationModel { get; set; }
    public string? ModerationModel { get; set; }
    public string ApiKeyHeader { get; set; } = "Authorization";
    public string ApiKeyPrefix { get; set; } = "Bearer";
    public Dictionary<string, string> Headers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> QueryParameters { get; set; } = new(StringComparer.Ordinal);
    public int TimeoutSeconds { get; set; } = 300;
    public int ConnectTimeoutSeconds { get; set; } = 15;
    public int MaxConnectionsPerServer { get; set; } = 16;
    public bool AllowInsecureHttpWithApiKey { get; set; }
    public int MaximumErrorBodyCharacters { get; set; } = 16384;

    public static bool IsValid(OpenAIOptions options)
    {
        if (!Uri.TryCreate(options.Url, UriKind.Absolute, out var url) ||
            (url.Scheme != "https" && url.Scheme != "http") ||
            !string.IsNullOrEmpty(url.UserInfo) || !string.IsNullOrEmpty(url.Query) ||
            !string.IsNullOrEmpty(url.Fragment) || string.IsNullOrWhiteSpace(url.Host))
            return false;
        if (url.Scheme == "http" && !options.AllowInsecureHttpWithApiKey &&
            (!string.IsNullOrWhiteSpace(options.ApiKey) || options.Headers.Count > 0))
            return false;
        return !string.IsNullOrWhiteSpace(options.Model) &&
            options.TimeoutSeconds is > 0 and <= 86400 &&
            options.ConnectTimeoutSeconds is > 0 and <= 300 &&
            options.MaxConnectionsPerServer is > 0 and <= 1000 &&
            options.MaximumErrorBodyCharacters is > 0 and <= 1048576 &&
            !string.IsNullOrWhiteSpace(options.ApiKeyHeader) &&
            !options.Headers.Keys.Any(k => k.Equals(options.ApiKeyHeader, StringComparison.OrdinalIgnoreCase)
                || k.Equals("Host", StringComparison.OrdinalIgnoreCase)
                || k.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) &&
            !options.ApiKeyHeader.Equals("Host", StringComparison.OrdinalIgnoreCase) &&
            !options.ApiKeyHeader.Equals("Content-Length", StringComparison.OrdinalIgnoreCase);
    }
}
