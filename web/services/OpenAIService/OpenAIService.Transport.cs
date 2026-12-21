using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using web.Services.OpenAIService.Configuration;
using web.Services.OpenAIService.Dtos;
using web.Services.OpenAIService.Exceptions;
using web.Services.OpenAIService.Interfaces;

namespace web.Services.OpenAIService;

public sealed partial class OpenAIService : IOpenAIService
{
    private readonly HttpClient _client;
    private readonly OpenAIOptions _options;
    private readonly ILogger<OpenAIService> _logger;
    private readonly Uri _baseUrl;

    public OpenAIService(HttpClient client, IOptions<OpenAIOptions> options, ILogger<OpenAIService> logger)
    {
        _client = client;
        _options = options.Value;
        _logger = logger;
        if (!OpenAIOptions.IsValid(_options)) throw new ArgumentException("Invalid OpenAI options.");
        _baseUrl = new Uri(_options.Url.TrimEnd('/') + "/", UriKind.Absolute);
    }

    private CancellationTokenSource Deadline(CancellationToken cancellationToken)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
        return cts;
    }

    private static string Segment(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id is "." or "..") throw new ArgumentException("Invalid resource ID.", nameof(id));
        return Uri.EscapeDataString(id);
    }

    private Uri Endpoint(string endpoint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
        if (endpoint.StartsWith('/') || endpoint.Contains('\\') || endpoint.Contains('#') ||
            Uri.TryCreate(endpoint, UriKind.Absolute, out _))
            throw new ArgumentException("Use relative endpoints such as chat/completions, without leading slash.", nameof(endpoint));

        var uri = new Uri(_baseUrl, endpoint);
        if (uri.Scheme != _baseUrl.Scheme || uri.Authority != _baseUrl.Authority ||
            !uri.AbsolutePath.StartsWith(_baseUrl.AbsolutePath, StringComparison.Ordinal))
            throw new ArgumentException("Endpoint must remain inside the configured API URL.", nameof(endpoint));
        // Prevent escaped traversal, including encoded slashes/backslashes interpreted by proxies.
        var decoded = Uri.UnescapeDataString(uri.AbsolutePath);
        if (decoded.Contains('\\') || decoded.Split('/').Any(s => s is "." or ".."))
            throw new ArgumentException("Invalid endpoint path.", nameof(endpoint));

        if (_options.QueryParameters.Count == 0) return uri;
        var builder = new UriBuilder(uri);
        var existing = builder.Query.TrimStart('?');
        var extra = string.Join("&", _options.QueryParameters.Select(kv =>
            Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value)));
        builder.Query = string.IsNullOrEmpty(existing) ? extra : existing + "&" + extra;
        return builder.Uri;
    }

    private HttpRequestMessage BuildRequest(HttpMethod method, string endpoint, HttpContent? content, string accept)
    {
        var request = new HttpRequestMessage(method, Endpoint(endpoint)) { Content = content };
        try
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                var prefix = _options.ApiKeyPrefix?.Trim();
                request.Headers.Add(_options.ApiKeyHeader, string.IsNullOrEmpty(prefix) ?
                    _options.ApiKey : prefix + " " + _options.ApiKey);
            }
            foreach (var header in _options.Headers)
                request.Headers.Add(header.Key, header.Value);
            return request;
        }
        catch
        {
            request.Dispose();
            throw;
        }
    }

    // Only the route, without query parameters; never prompts, auth headers or response bodies.
    private static string SafeRoute(string endpoint) => endpoint.Split('?')[0];
    private static string? RequestId(HttpResponseMessage response) =>
        response.Headers.TryGetValues("x-request-id", out var ids) ? ids.FirstOrDefault() :
        response.Headers.TryGetValues("request-id", out ids) ? ids.FirstOrDefault() : null;

    private async Task EnsureSuccessAsync(HttpResponseMessage response, string route, CancellationToken token)
    {
        if (response.IsSuccessStatusCode) return;

        using var stream = await response.Content.ReadAsStreamAsync(token);
        using var reader = new StreamReader(stream);
        var chars = new char[_options.MaximumErrorBodyCharacters];
        var read = await reader.ReadBlockAsync(chars.AsMemory(), token);
        var body = new string(chars, 0, read);
        string? code = null;
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object &&
                error.TryGetProperty("code", out var field))
                code = field.ValueKind == JsonValueKind.String ? field.GetString() : field.GetRawText();
        }
        catch (JsonException) { }
        var retry = response.Headers.RetryAfter?.Delta;
        if (retry is null && response.Headers.RetryAfter?.Date is DateTimeOffset date)
            retry = date > DateTimeOffset.UtcNow ? date - DateTimeOffset.UtcNow : TimeSpan.Zero;
        throw new OpenAIApiException(response.StatusCode, route, RequestId(response), body, retry, code);
    }

    private async Task<HttpResponseMessage> SendCheckedAsync(HttpRequestMessage request, string endpoint, CancellationToken token)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        var route = SafeRoute(endpoint);
        HttpResponseMessage? response = null;
        try
        {
            response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            _logger.LogDebug("AI {Method} {Route}: HTTP {Status}; headers after {DurationMs} ms",
                request.Method, route, (int)response.StatusCode, started.ElapsedMilliseconds);
            await EnsureSuccessAsync(response, route, token);
            return response;
        }
        catch
        {
            response?.Dispose();
            throw;
        }
    }

    private async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, string endpoint, CancellationToken token)
    {
        try
        {
            using var stream = await response.Content.ReadAsStreamAsync(token);
            return await JsonSerializer.DeserializeAsync<T>(stream, OpenAIJson.Options, token)
                   ?? throw new OpenAIProtocolException($"Null JSON response from {SafeRoute(endpoint)}.");
        }
        catch (JsonException ex)
        {
            throw new OpenAIProtocolException($"Unexpected JSON response from {SafeRoute(endpoint)}.", ex);
        }
    }

    private async Task<T> SendContentAsync<T>(HttpMethod method, string endpoint, HttpContent? content, CancellationToken cancellationToken)
    {
        using (content)
        using (var deadline = Deadline(cancellationToken))
        using (var request = BuildRequest(method, endpoint, content, "application/json"))
        using (var response = await SendCheckedAsync(request, endpoint, deadline.Token))
            return await ReadJsonAsync<T>(response, endpoint, deadline.Token);
    }

    private async Task<ApiBinary> SendBinaryContentAsync(HttpMethod method, string endpoint, HttpContent? content, CancellationToken cancellationToken)
    {
        using (content)
        using (var deadline = Deadline(cancellationToken))
        using (var request = BuildRequest(method, endpoint, content, "*/*"))
        using (var response = await SendCheckedAsync(request, endpoint, deadline.Token))
            return new(await response.Content.ReadAsByteArrayAsync(deadline.Token),
                response.Content.Headers.ContentType?.ToString(), RequestId(response));
    }

    private static HttpContent? JsonContentOf(object? body)
    {
        if (body is null) return null;
        if (body is OpenAIObject { AdditionalProperties: { Count: > 0 } extra })
        {
            var known = body.GetType().GetProperties()
                .Where(p => p.Name != nameof(OpenAIObject.AdditionalProperties) &&
                    p.GetCustomAttributes(typeof(System.Text.Json.Serialization.JsonIgnoreAttribute), true).Length == 0)
                .Select(p => JsonNamingPolicy.SnakeCaseLower.ConvertName(p.Name))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (extra.Keys.Any(known.Contains))
                throw new ArgumentException("AdditionalProperties must not duplicate typed request fields.");
        }
        return JsonContent.Create(body, body.GetType(), options: OpenAIJson.Options);
    }

    public Task<T> SendAsync<T>(HttpMethod method, string endpoint, object? body = null, CancellationToken cancellationToken = default)
        => SendContentAsync<T>(method, endpoint, JsonContentOf(body), cancellationToken);

    public Task<ApiBinary> SendBinaryAsync(HttpMethod method, string endpoint, object? body = null, CancellationToken cancellationToken = default)
        => SendBinaryContentAsync(method, endpoint, JsonContentOf(body), cancellationToken);

    /// <summary>Takes ownership of form and its HttpContent items.</summary>
    public Task<T> SendMultipartAsync<T>(string endpoint, MultipartFormDataContent form, CancellationToken cancellationToken = default)
        => SendContentAsync<T>(HttpMethod.Post, endpoint, form, cancellationToken);

    public Task<ApiBinary> SendMultipartBinaryAsync(string endpoint, MultipartFormDataContent form, CancellationToken cancellationToken = default)
        => SendBinaryContentAsync(HttpMethod.Post, endpoint, form, cancellationToken);

    public async Task CopyBinaryToAsync(HttpMethod method, string endpoint, Stream destination, object? body = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        using var content = JsonContentOf(body);
        using var deadline = Deadline(cancellationToken);
        using var request = BuildRequest(method, endpoint, content, "*/*");
        using var response = await SendCheckedAsync(request, endpoint, deadline.Token);
        await response.Content.CopyToAsync(destination, deadline.Token);
    }

    // A generic SSE stream. One event can contain multiple data: lines.
    public async IAsyncEnumerable<ApiStreamEvent> StreamAsync(string endpoint, object body,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var deadline = Deadline(cancellationToken);
        var token = deadline.Token;
        using var content = JsonContentOf(body);
        using var request = BuildRequest(HttpMethod.Post, endpoint, content, "text/event-stream");
        using var response = await SendCheckedAsync(request, endpoint, token);
        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
            throw new OpenAIProtocolException($"Expected text/event-stream from {SafeRoute(endpoint)}.");

        using var stream = await response.Content.ReadAsStreamAsync(token);
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        string? eventName = null;
        string? id = null;
        List<string> data = [];
        while (await reader.ReadLineAsync(token) is { } line)
        {
            if (line.Length == 0)
            {
                if (data.Count > 0)
                {
                    var item = new ApiStreamEvent(eventName, string.Join("\n", data), id);
                    yield return item;
                    if (item.IsDone) yield break;
                    data.Clear();
                }
                eventName = null;
                continue;
            }
            if (line.StartsWith(':')) continue;
            var colon = line.IndexOf(':');
            var field = colon < 0 ? line : line[..colon];
            var value = colon < 0 ? "" : line[(colon + 1)..];
            if (value.StartsWith(' ')) value = value[1..];
            switch (field)
            {
                case "event": eventName = value; break;
                case "id": if (!value.Contains('\0')) id = value; break;
                case "data": data.Add(value); break;
            }
        }
        // Tolerate providers that finish without a final blank separator.
        if (data.Count > 0) yield return new ApiStreamEvent(eventName, string.Join("\n", data), id);
    }

    private static T ParseStream<T>(ApiStreamEvent sse)
    {
        try
        {
            using var doc = JsonDocument.Parse(sse.Data);
            if (sse.Event == "error" ||
                (doc.RootElement.ValueKind == JsonValueKind.Object &&
                 doc.RootElement.TryGetProperty("error", out var error) && error.ValueKind != JsonValueKind.Null) ||
                (doc.RootElement.ValueKind == JsonValueKind.Object &&
                 doc.RootElement.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String &&
                 type.GetString() == "error"))
                throw new OpenAIProtocolException("The provider reported an error inside its SSE stream.");
            return sse.Deserialize<T>();
        }
        catch (JsonException ex)
        {
            throw new OpenAIProtocolException("Invalid JSON in SSE event.", ex);
        }
    }

    private string Model(string? requested, string? specialized = null) =>
        !string.IsNullOrWhiteSpace(requested) ? requested :
        !string.IsNullOrWhiteSpace(specialized) ? specialized : _options.Model;
}
