using System.Globalization;
using System.Net;
using System.Text.Json;
using web.Services.Mambeno.Dtos.Categories;
using web.Services.Mambeno.Dtos.Health;
using web.Services.Mambeno.Dtos.Recipes;
using web.Services.Mambeno.Interfaces;

namespace web.Services.Mambeno;

/// <summary>
/// The family's API in front of Mambeno (about 4,800 recipes). Only GET calls. Plain HTTP and JSON. Every failure becomes a
/// <see cref="MambenoException"/>. The service does not log: the manager does.
/// </summary>
public class MambenoService(
    IMambenoConfigurationProvider configurationProvider,
    MambenoHttpClientFactory httpClientFactory) : IMambenoService
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private const string OfflineMessage = "Mambeno kan ikke nås lige nu.";

    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default) =>
        (await configurationProvider.GetActiveConfigurationAsync(cancellationToken)).IsConfigured;

    public async Task<List<CategoryResponseDto>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        [.. (await GetAsync<List<CategoryResponseDto?>>("api/v1/categories", Answer.Required, cancellationToken))!.OfType<CategoryResponseDto>()];

    public Task<CategoryResponseDto?> GetCategoryAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<CategoryResponseDto>($"api/v1/categories/{Number(id)}", Answer.NullWhenNotFound, cancellationToken);

    public async Task<SearchRecipesResponseDto> SearchRecipesAsync(SearchRecipesRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return (await GetAsync<SearchRecipesResponseDto>("api/v1/recipes" + ToQueryString(request), Answer.Required, cancellationToken))!;
    }

    public Task<RecipeResponseDto?> GetRecipeAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<RecipeResponseDto>($"api/v1/recipes/{Number(id)}", Answer.NullWhenNotFound, cancellationToken);

    public async Task<HealthResponseDto> GetStatusAsync(CancellationToken cancellationToken = default) =>
        (await GetAsync<HealthResponseDto>("Health", Answer.UnavailableIsAnAnswer, cancellationToken))!;

    /// <summary>The query string for <c>GET /api/v1/recipes</c>, with empty filters left out.</summary>
    internal static string ToQueryString(SearchRecipesRequestDto request)
    {
        var parts = new List<string>();
        void Add(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                parts.Add(name + "=" + Uri.EscapeDataString(value.Trim()));
            }
        }

        Add("search", request.Search);
        Add("category", request.Category);
        Add("categoryId", request.CategoryId?.ToString(CultureInfo.InvariantCulture));
        Add("maxTotalMinutes", request.MaxTotalMinutes is > 0 and var minutes ? minutes.ToString(CultureInfo.InvariantCulture) : null);
        foreach (var ingredient in request.Ingredients)
        {
            Add("ingredient", ingredient);
        }

        // UTC with "Z", so the "+" of an offset never needs escaping.
        Add("modifiedSince", request.ModifiedSince?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
        Add("sort", request.Sort);
        Add("page", Math.Max(1, request.Page).ToString(CultureInfo.InvariantCulture));
        Add("pageSize", Math.Clamp(request.PageSize, 1, SearchRecipesRequestDto.MaxPageSize).ToString(CultureInfo.InvariantCulture));
        return "?" + string.Join('&', parts);
    }

    /// <summary>A failed answer as an exception with a short Danish message. The API's own detail is English and is left out.</summary>
    internal static MambenoException ToException(HttpStatusCode status) => status switch
    {
        // 401 is about the app's own key (Mambeno:ApiKey), so it is not passed on as 401.
        HttpStatusCode.Unauthorized => new(HttpStatusCode.BadGateway, MambenoProblem.Unauthorized, "Mambeno afviste nøglen.", status),
        HttpStatusCode.Forbidden => new(HttpStatusCode.Forbidden, MambenoProblem.Unauthorized, "Mambeno afviste nøglen.", status),
        HttpStatusCode.BadRequest => new(status, MambenoProblem.Invalid, "Mambeno kunne ikke bruge søgningen.", status),
        _ => new(status, MambenoProblem.Failed, "Mambeno svarede med en fejl.", status),
    };

    private async Task<T?> GetAsync<T>(string endpoint, Answer answer, CancellationToken cancellationToken)
        where T : class
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        using var client = httpClientFactory.Create(settings);
        using var message = new HttpRequestMessage(HttpMethod.Get, endpoint);
        using var response = await SendAsync(client, message, cancellationToken);
        if (answer == Answer.NullWhenNotFound && response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        // The health check answers 503 with the same body when the data is stale.
        if (!response.IsSuccessStatusCode && !(answer == Answer.UnavailableIsAnAnswer && response.StatusCode == HttpStatusCode.ServiceUnavailable))
        {
            throw ToException(response.StatusCode);
        }

        return await ReadJsonAsync<T>(response, endpoint, cancellationToken);
    }

    // Every call goes through here, so network errors and timeouts become 502/504 (services.md rule 15).
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage message, CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(message, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new MambenoException(HttpStatusCode.BadGateway, MambenoProblem.Offline, OfflineMessage, innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Mambeno:RequestTimeoutSeconds decides how long a call may take.
            throw new MambenoException(HttpStatusCode.GatewayTimeout, MambenoProblem.Offline, OfflineMessage, innerException: ex);
        }
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, string endpoint, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            return JsonSerializer.Deserialize<T>(payload, JsonOptions) ?? throw new JsonException("Svaret var tomt.");
        }
        catch (JsonException ex)
        {
            // The family sees the message. The endpoint and the type are in the inner exception, which the manager logs.
            var inner = new JsonException($"Uventet svar fra Mambeno på {endpoint.Split('?')[0]}: kunne ikke læses som {typeof(T).Name}. {ex.Message}", ex);
            throw new MambenoException(HttpStatusCode.BadGateway, MambenoProblem.Failed, "Mambeno svarede med noget uventet.", response.StatusCode, inner);
        }
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private enum Answer
    {
        /// <summary>Must answer 2xx.</summary>
        Required,

        /// <summary>A single item: 404 means "does not exist".</summary>
        NullWhenNotFound,

        /// <summary>The health check: 503 is a normal answer.</summary>
        UnavailableIsAnAnswer,
    }
}
