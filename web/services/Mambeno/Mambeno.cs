using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using web.Services.Mambeno.Dtos;
using web.Services.Mambeno.Interface;

namespace web.Services.Mambeno;

/// <summary>
/// Klient til Mambeno API baseret på den vedlagte OpenAPI-definition.
/// </summary>
public class Mambeno : IMambeno
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<Mambeno> _logger;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public Mambeno(HttpClient httpClient, IConfiguration configuration, ILogger<Mambeno> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // BaseUrl findes ikke i OpenAPI og skal konfigureres af applikationen.
        var baseUrl = _configuration["Mambeno:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl) || !Uri.TryCreate(baseUrl, UriKind.Absolute, out var address)
            || (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp))
            throw new InvalidOperationException("Mambeno:BaseUrl skal være en absolut HTTP(S)-adresse i konfigurationen.");

        _httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/", UriKind.Absolute);
        var timeoutSetting = _configuration["Mambeno:TimeoutSeconds"];
        if (!string.IsNullOrWhiteSpace(timeoutSetting))
        {
            if (!int.TryParse(timeoutSetting, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) || seconds < 1)
                throw new InvalidOperationException("Mambeno:TimeoutSeconds skal være et positivt heltal.");
            _httpClient.Timeout = TimeSpan.FromSeconds(seconds);
        }
    }

    /// <summary>
    /// Get all categories with their recipe count.
    /// GET /api/v1/categories. Kræver API-nøgle eller master key.
    /// </summary>
    public async Task<GetAllCategoriesResponseDto> GetAllCategoriesAsync(GetAllCategoriesRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = "api/v1/categories";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/v1/categories", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<GetAllCategoriesResponseDto>(httpResponse, "/api/v1/categories", cancellationToken);
    }

    /// <summary>
    /// Get a single category.
    /// GET /api/v1/categories/{id}. Kræver API-nøgle eller master key.
    /// </summary>
    public async Task<GetCategoryByIdResponseDto> GetCategoryByIdAsync(GetCategoryByIdRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = $"api/v1/categories/{request.Id.ToString(CultureInfo.InvariantCulture)}";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/v1/categories/{id}", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<GetCategoryByIdResponseDto>(httpResponse, "/api/v1/categories/{id}", cancellationToken);
    }

    /// <summary>
    /// Get the API status, including when the recipe data was last synced from Mambeno.
    /// GET /api/Health/Get. Offentligt endpoint.
    /// </summary>
    public async Task<GetHealthResponseDto> GetHealthAsync(GetHealthRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = "api/Health/Get";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl, anonymous: true);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Health/Get", new[] { HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<GetHealthResponseDto>(httpResponse, "/api/Health/Get", cancellationToken);
    }

    /// <summary>
    /// Get the default image.
    /// GET /api/Images/GetDefault. Offentligt endpoint.
    /// </summary>
    public async Task<GetDefaultImageResponseDto> GetDefaultImageAsync(GetDefaultImageRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = "api/Images/GetDefault";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl, anonymous: true);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Images/GetDefault", new[] { HttpStatusCode.OK }, cancellationToken);

        // Modtag binært PNG-indhold (ingen JSON-deserialisering).
        var bytes = await httpResponse.Content.ReadAsByteArrayAsync(cancellationToken);
        return new GetDefaultImageResponseDto { ImageBytes = bytes };
    }

    /// <summary>
    /// List the ingredients used in the recipes, the most used first.
    /// GET /api/Ingredients/Search. Kræver API-nøgle eller master key.
    /// </summary>
    public async Task<SearchIngredientsResponseDto> SearchIngredientsAsync(SearchIngredientsRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = "api/Ingredients/Search";
        var queryParts = new List<string>();
        if (request.Search is not null) queryParts.Add("search=" + Uri.EscapeDataString(request.Search));
        if (request.IsStaple.HasValue) queryParts.Add("isStaple=" + Uri.EscapeDataString(request.IsStaple.Value.ToString().ToLowerInvariant()));
        if (request.IsManual.HasValue) queryParts.Add("isManual=" + Uri.EscapeDataString(request.IsManual.Value.ToString().ToLowerInvariant()));
        if (request.Page.HasValue && (request.Page.Value < 1 || request.Page.Value > 2147483647))
            throw new ArgumentOutOfRangeException(nameof(request), "page skal være mellem 1 og 2147483647. ");
        if (request.Page.HasValue) queryParts.Add("page=" + Uri.EscapeDataString(request.Page.Value.ToString(CultureInfo.InvariantCulture)));
        if (request.PageSize.HasValue && (request.PageSize.Value < 1 || request.PageSize.Value > 500))
            throw new ArgumentOutOfRangeException(nameof(request), "pageSize skal være mellem 1 og 500. ");
        if (request.PageSize.HasValue) queryParts.Add("pageSize=" + Uri.EscapeDataString(request.PageSize.Value.ToString(CultureInfo.InvariantCulture)));
        if (queryParts.Count > 0) requestUrl += "?" + string.Join("&", queryParts);

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Ingredients/Search", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<SearchIngredientsResponseDto>(httpResponse, "/api/Ingredients/Search", cancellationToken);
    }

    /// <summary>
    /// Get a single ingredient with its classification.
    /// GET /api/Ingredients/GetById/{id}. Kræver API-nøgle eller master key.
    /// </summary>
    public async Task<GetIngredientByIdResponseDto> GetIngredientByIdAsync(GetIngredientByIdRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = $"api/Ingredients/GetById/{request.Id.ToString(CultureInfo.InvariantCulture)}";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Ingredients/GetById/{id}", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<GetIngredientByIdResponseDto>(httpResponse, "/api/Ingredients/GetById/{id}", cancellationToken);
    }

    /// <summary>
    /// Correct whether an ingredient is a pantry staple.
    /// PUT /api/Ingredients/Update/{id}. Kræver master key.
    /// </summary>
    public async Task<UpdateIngredientResponseDto> UpdateIngredientAsync(UpdateIngredientRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = $"api/Ingredients/Update/{request.Id.ToString(CultureInfo.InvariantCulture)}";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Put, requestUrl, masterOnly: true);

        // Serialisér kun felter fra OpenAPI-request body som JSON.
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(new { isStaple = request.IsStaple }, _jsonOptions), Encoding.UTF8, "application/json");

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Ingredients/Update/{id}", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<UpdateIngredientResponseDto>(httpResponse, "/api/Ingredients/Update/{id}", cancellationToken);
    }

    /// <summary>
    /// Get all API keys, sorted by name. The key values are never shown.
    /// GET /api/Keys/GetAll. Kræver master key.
    /// </summary>
    public async Task<GetAllKeysResponseDto> GetAllKeysAsync(GetAllKeysRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = "api/Keys/GetAll";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl, masterOnly: true);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Keys/GetAll", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<GetAllKeysResponseDto>(httpResponse, "/api/Keys/GetAll", cancellationToken);
    }

    /// <summary>
    /// Get a single API key. The key value is never shown.
    /// GET /api/Keys/GetById/{id}. Kræver master key.
    /// </summary>
    public async Task<GetKeyByIdResponseDto> GetKeyByIdAsync(GetKeyByIdRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = $"api/Keys/GetById/{request.Id.ToString("D")}";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl, masterOnly: true);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Keys/GetById/{id}", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<GetKeyByIdResponseDto>(httpResponse, "/api/Keys/GetById/{id}", cancellationToken);
    }

    /// <summary>
    /// Create an API key.
    /// POST /api/Keys/Create. Kræver master key.
    /// </summary>
    public async Task<CreateKeyResponseDto> CreateKeyAsync(CreateKeyRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = "api/Keys/Create";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Post, requestUrl, masterOnly: true);

        // Serialisér kun felter fra OpenAPI-request body som JSON.
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(new { name = request.Name, contactName = request.ContactName, contactNote = request.ContactNote, expiresAt = request.ExpiresAt }, _jsonOptions), Encoding.UTF8, "application/json");

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Keys/Create", new[] { HttpStatusCode.Created }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<CreateKeyResponseDto>(httpResponse, "/api/Keys/Create", cancellationToken);
    }

    /// <summary>
    /// Update an API key.
    /// PUT /api/Keys/Update/{id}. Kræver master key.
    /// </summary>
    public async Task<UpdateKeyResponseDto> UpdateKeyAsync(UpdateKeyRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = $"api/Keys/Update/{request.Id.ToString("D")}";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Put, requestUrl, masterOnly: true);

        // Serialisér kun felter fra OpenAPI-request body som JSON.
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(new { name = request.Name, contactName = request.ContactName, contactNote = request.ContactNote, expiresAt = request.ExpiresAt, isActive = request.IsActive }, _jsonOptions), Encoding.UTF8, "application/json");

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Keys/Update/{id}", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<UpdateKeyResponseDto>(httpResponse, "/api/Keys/Update/{id}", cancellationToken);
    }

    /// <summary>
    /// Delete an API key. It stops working immediately.
    /// DELETE /api/Keys/Delete/{id}. Kræver master key.
    /// </summary>
    public async Task<DeleteKeyResponseDto> DeleteKeyAsync(DeleteKeyRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = $"api/Keys/Delete/{request.Id.ToString("D")}";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Delete, requestUrl, masterOnly: true);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Keys/Delete/{id}", new[] { HttpStatusCode.NoContent }, cancellationToken);

        // HTTP 204 indeholder ingen response body.
        return new DeleteKeyResponseDto();
    }

    /// <summary>
    /// Give an API key a new value.
    /// POST /api/Keys/Rollover/{id}. Kræver master key.
    /// </summary>
    public async Task<RolloverKeyResponseDto> RolloverKeyAsync(RolloverKeyRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = $"api/Keys/Rollover/{request.Id.ToString("D")}";

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Post, requestUrl, masterOnly: true);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Keys/Rollover/{id}", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<RolloverKeyResponseDto>(httpResponse, "/api/Keys/Rollover/{id}", cancellationToken);
    }

    /// <summary>
    /// Search the application log, newest first.
    /// GET /api/Logs/Search. Kræver master key.
    /// </summary>
    public async Task<SearchLogsResponseDto> SearchLogsAsync(SearchLogsRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = "api/Logs/Search";
        var queryParts = new List<string>();
        if (request.Level is not null) queryParts.Add("level=" + Uri.EscapeDataString(request.Level));
        if (request.Text is not null) queryParts.Add("text=" + Uri.EscapeDataString(request.Text));
        if (request.FromUtc.HasValue) queryParts.Add("fromUtc=" + Uri.EscapeDataString(request.FromUtc.Value.ToString("O", CultureInfo.InvariantCulture)));
        if (request.ToUtc.HasValue) queryParts.Add("toUtc=" + Uri.EscapeDataString(request.ToUtc.Value.ToString("O", CultureInfo.InvariantCulture)));
        if (request.Page.HasValue && (request.Page.Value < 1 || request.Page.Value > 2147483647))
            throw new ArgumentOutOfRangeException(nameof(request), "page skal være mellem 1 og 2147483647. ");
        if (request.Page.HasValue) queryParts.Add("page=" + Uri.EscapeDataString(request.Page.Value.ToString(CultureInfo.InvariantCulture)));
        if (request.PageSize.HasValue && (request.PageSize.Value < 1 || request.PageSize.Value > 500))
            throw new ArgumentOutOfRangeException(nameof(request), "pageSize skal være mellem 1 og 500. ");
        if (request.PageSize.HasValue) queryParts.Add("pageSize=" + Uri.EscapeDataString(request.PageSize.Value.ToString(CultureInfo.InvariantCulture)));
        if (queryParts.Count > 0) requestUrl += "?" + string.Join("&", queryParts);

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl, masterOnly: true);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/Logs/Search", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<SearchLogsResponseDto>(httpResponse, "/api/Logs/Search", cancellationToken);
    }

    /// <summary>
    /// Search and filter recipes.
    /// GET /api/v1/recipes. Kræver API-nøgle eller master key.
    /// </summary>
    public async Task<SearchRecipesResponseDto> SearchRecipesAsync(SearchRecipesRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = "api/v1/recipes";
        var queryParts = new List<string>();
        if (request.Search is not null) queryParts.Add("search=" + Uri.EscapeDataString(request.Search));
        if (request.Category is not null) queryParts.Add("category=" + Uri.EscapeDataString(request.Category));
        if (request.CategoryId.HasValue) queryParts.Add("categoryId=" + Uri.EscapeDataString(request.CategoryId.Value.ToString(CultureInfo.InvariantCulture)));
        if (request.Difficulty is not null && request.Difficulty is not ("Let" or "Middel" or "Svær"))
            throw new ArgumentException("Difficulty skal være Let, Middel eller Svær.", nameof(request));
        if (request.Difficulty is not null) queryParts.Add("difficulty=" + Uri.EscapeDataString(request.Difficulty));
        if (request.MaxTotalMinutes.HasValue) queryParts.Add("maxTotalMinutes=" + Uri.EscapeDataString(request.MaxTotalMinutes.Value.ToString(CultureInfo.InvariantCulture)));
        if (request.Ingredient is not null)
        {
            foreach (var value in request.Ingredient)
            {
                if (value is null) throw new ArgumentException("Elementer i query-listen må ikke være null.", nameof(request));
                queryParts.Add("ingredient=" + Uri.EscapeDataString(value));
            }
        }
        if (request.ModifiedSince.HasValue) queryParts.Add("modifiedSince=" + Uri.EscapeDataString(request.ModifiedSince.Value.ToString("O", CultureInfo.InvariantCulture)));
        if (request.Sort is not null && request.Sort is not ("Title" or "LastModified" or "TotalTime"))
            throw new ArgumentException("Sort skal være Title, LastModified eller TotalTime.", nameof(request));
        if (request.Sort is not null) queryParts.Add("sort=" + Uri.EscapeDataString(request.Sort));
        if (request.Page.HasValue && (request.Page.Value < 1))
            throw new ArgumentOutOfRangeException(nameof(request), "page skal være mellem 1 og +uendelig. ");
        if (request.Page.HasValue) queryParts.Add("page=" + Uri.EscapeDataString(request.Page.Value.ToString(CultureInfo.InvariantCulture)));
        if (request.PageSize.HasValue && (request.PageSize.Value < 1 || request.PageSize.Value > 200))
            throw new ArgumentOutOfRangeException(nameof(request), "pageSize skal være mellem 1 og 200. ");
        if (request.PageSize.HasValue) queryParts.Add("pageSize=" + Uri.EscapeDataString(request.PageSize.Value.ToString(CultureInfo.InvariantCulture)));
        if (request.Servings.HasValue && (request.Servings.Value < 1 || request.Servings.Value > 100))
            throw new ArgumentOutOfRangeException(nameof(request), "servings skal være mellem 1 og 100. ");
        if (request.Servings.HasValue) queryParts.Add("servings=" + Uri.EscapeDataString(request.Servings.Value.ToString(CultureInfo.InvariantCulture)));
        if (queryParts.Count > 0) requestUrl += "?" + string.Join("&", queryParts);

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/v1/recipes", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<SearchRecipesResponseDto>(httpResponse, "/api/v1/recipes", cancellationToken);
    }

    /// <summary>
    /// Get a single recipe.
    /// GET /api/v1/recipes/{id}. Kræver API-nøgle eller master key.
    /// </summary>
    public async Task<GetRecipeByIdResponseDto> GetRecipeByIdAsync(GetRecipeByIdRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Opbyg URL med path-parametre og eventuelle query-parametre.
        var requestUrl = $"api/v1/recipes/{request.Id.ToString(CultureInfo.InvariantCulture)}";
        var queryParts = new List<string>();
        if (request.Servings.HasValue && (request.Servings.Value < 1 || request.Servings.Value > 100))
            throw new ArgumentOutOfRangeException(nameof(request), "servings skal være mellem 1 og 100. ");
        if (request.Servings.HasValue) queryParts.Add("servings=" + Uri.EscapeDataString(request.Servings.Value.ToString(CultureInfo.InvariantCulture)));
        if (queryParts.Count > 0) requestUrl += "?" + string.Join("&", queryParts);

        // Klargør request og authentication efter endpointets adgangskrav.
        using var httpRequest = CreateRequest(HttpMethod.Get, requestUrl);

        // Afsend med CancellationToken og kontrollér præcise forventede HTTP-statuskoder.
        using var httpResponse = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await CheckResponseAsync(httpResponse, "/api/v1/recipes/{id}", new[] { HttpStatusCode.OK }, cancellationToken);

        // Deserialisér det dokumenterede JSON-response; behold detaljer ved fejl.
        return await ReadJsonAsync<GetRecipeByIdResponseDto>(httpResponse, "/api/v1/recipes/{id}", cancellationToken);
    }

    // Fælles oprettelse af HTTP-request. Følsomme nøgler logges aldrig.
    private HttpRequestMessage CreateRequest(HttpMethod method, string requestUrl, bool masterOnly = false, bool anonymous = false)
    {
        var request = new HttpRequestMessage(method, requestUrl);
        if (anonymous) return request;

        var standardKey = _configuration["Mambeno:ApiKey"];
        var apiKey = masterOnly
            ? _configuration["Mambeno:MasterApiKey"]
            : !string.IsNullOrWhiteSpace(standardKey) ? standardKey : _configuration["Mambeno:MasterApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            request.Dispose();
            throw new InvalidOperationException(masterOnly
                ? "Mambeno:MasterApiKey skal konfigureres for dette endpoint."
                : "Mambeno:ApiKey eller Mambeno:MasterApiKey skal konfigureres.");
        }

        request.Headers.Add("x-api-key", apiKey);
        request.Headers.Accept.ParseAdd("application/json");
        return request;
    }

    // Alle dokumenterede successtatusser kontrolleres eksplicit; 503 er kun gyldig på Health.
    private async Task CheckResponseAsync(HttpResponseMessage response, string endpoint,
        IReadOnlyCollection<HttpStatusCode> acceptedStatuses, CancellationToken cancellationToken)
    {
        if (acceptedStatuses.Contains(response.StatusCode))
        {
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
                _logger.LogWarning("Mambeno Health returnerede HTTP 503 for {Endpoint}.", endpoint);
            return;
        }

        // En 400/404 kan indeholde RFC 7807 ProblemDetails eller ValidationProblemDetails.
        // Undgå at logge body, API-nøgler og query-parametre.
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "ukendt";
        string? title = null;
        string? detail = null;
        string? validationSummary = null;
        if (contentType.Contains("json", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                using var problem = JsonDocument.Parse(body);
                if (problem.RootElement.ValueKind == JsonValueKind.Object)
                {
                    if (problem.RootElement.TryGetProperty("title", out var problemTitle) && problemTitle.ValueKind == JsonValueKind.String)
                        title = problemTitle.GetString();
                    if (problem.RootElement.TryGetProperty("detail", out var problemDetail) && problemDetail.ValueKind == JsonValueKind.String)
                        detail = problemDetail.GetString();
                    if (problem.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                        validationSummary = "Valideringsfelter: " + string.Join(", ", errors.EnumerateObject().Select(x => x.Name));
                }
            }
            catch (JsonException)
            {
                // Svar som ikke er gyldig JSON må ikke skjule den oprindelige HTTP-fejl.
            }
        }

        var expected = string.Join(", ", acceptedStatuses.Select(x => ((int)x).ToString(CultureInfo.InvariantCulture)));
        var message = $"Mambeno {endpoint}: HTTP {(int)response.StatusCode} ({response.ReasonPhrase}); forventet {expected}; Content-Type: {contentType}.";
        if (!string.IsNullOrWhiteSpace(title)) message += $" Titel: {title}.";
        if (!string.IsNullOrWhiteSpace(detail)) message += $" Detalje: {detail}.";
        if (!string.IsNullOrWhiteSpace(validationSummary)) message += $" {validationSummary}.";
        _logger.LogWarning("Mambeno-kald fejlede for {Endpoint}: HTTP {StatusCode}; forventet {Expected}.",
            endpoint, (int)response.StatusCode, expected);
        throw new HttpRequestException(message, null, response.StatusCode);
    }

    // JSON behandles også ved content-type text/plain og text/json fra OpenAPI.
    private async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, string endpoint, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var value = await JsonSerializer.DeserializeAsync<T>(stream, _jsonOptions, cancellationToken);
            return value ?? throw new JsonException("API returnerede JSON null i stedet for et objekt/array.");
        }
        catch (JsonException exception)
        {
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "ukendt";
            throw new JsonException($"Mambeno {endpoint}: ugyldigt JSON-response; HTTP {(int)response.StatusCode}; Content-Type: {contentType}.", exception);
        }
    }
}
