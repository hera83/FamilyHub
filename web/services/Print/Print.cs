using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using web.Services.Print.Dtos;
using web.Services.Print.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace web.Services.Print;

/// <summary>HttpClient-baseret integration til Print API.</summary>
public sealed class Print : IPrint
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<Print> _logger;
    private readonly string? _masterApiKey;
    private readonly string? _apiKey;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public Print(HttpClient httpClient, IConfiguration configuration, ILogger<Print> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        ArgumentNullException.ThrowIfNull(configuration);

        var baseUrl = configuration["Print:BaseUrl"];
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var address) ||
            (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps))
            throw new InvalidOperationException("Print:BaseUrl skal være en absolut HTTP(S)-adresse.");

        // Afsluttende / sikrer, at relative /api-stier kombineres korrekt med BaseUrl.
        _httpClient.BaseAddress = new Uri(baseUrl!.TrimEnd('/') + "/", UriKind.Absolute);
        _masterApiKey = configuration["Print:MasterApiKey"];
        _apiKey = configuration["Print:ApiKey"];
        if (int.TryParse(configuration["Print:TimeoutSeconds"], out var seconds))
        {
            if (seconds < 1) throw new InvalidOperationException("Print:TimeoutSeconds skal være mindst 1.");
            _httpClient.Timeout = TimeSpan.FromSeconds(seconds);
        }
    }

    /// <summary>POST /api/Discovery/Start. Access: Master key only.</summary>
    public async Task<StartDiscoveryResponseDto> StartDiscoveryAsync(StartDiscoveryRequestDto? requestDto = null, CancellationToken cancellationToken = default)
    {
        if (requestDto?.TimeoutSeconds is int timeout && (timeout < 1 || timeout > 30))
            throw new ArgumentOutOfRangeException(nameof(requestDto), "TimeoutSeconds skal være 1-30.");
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = "api/Discovery/Start";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Serialisér JSON-body, hvis der er en body til requesten.
        if (requestDto is not null)
        {
            var body = JsonSerializer.Serialize(requestDto, _jsonOptions);
            httpRequest.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<StartDiscoveryResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>GET /api/Discovery/GetById/{id}. Access: Master key only.</summary>
    public async Task<GetByIdDiscoveryResponseDto> GetByIdDiscoveryAsync(GetByIdDiscoveryRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Discovery/GetById/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<GetByIdDiscoveryResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>GET /api/Health/Get. Access: Everyone, also without a key.</summary>
    public async Task<GetHealthResponseDto> GetHealthAsync(GetHealthRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = "api/Health/Get";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        // Health/Get er offentlig ifølge endpoint-beskrivelsen; send ikke API-nøgle.
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<GetHealthResponseDto>(httpRequest, cancellationToken, allowServiceUnavailable: true).ConfigureAwait(false);
    }

    /// <summary>GET /api/Keys/GetAll. Access: Master key only.</summary>
    public async Task<List<GetAllKeysResponseDto>> GetAllKeysAsync(GetAllKeysRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = "api/Keys/GetAll";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<List<GetAllKeysResponseDto>>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>GET /api/Keys/GetById/{id}. Access: Master key only.</summary>
    public async Task<GetByIdKeysResponseDto> GetByIdKeysAsync(GetByIdKeysRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Keys/GetById/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<GetByIdKeysResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>POST /api/Keys/Create. Access: Master key only.</summary>
    public async Task<CreateKeysResponseDto> CreateKeysAsync(CreateKeysRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        if (requestDto.Name is null) throw new ArgumentException("Name skal udfyldes.", nameof(requestDto));
        if (requestDto.Name.Length > 200) throw new ArgumentException("Name må højst have 200 tegn.", nameof(requestDto));
        if (requestDto.ContactName?.Length > 200) throw new ArgumentException("ContactName må højst have 200 tegn.", nameof(requestDto));
        if (requestDto.ContactNote?.Length > 1000) throw new ArgumentException("ContactNote må højst have 1000 tegn.", nameof(requestDto));
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = "api/Keys/Create";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Serialisér JSON-body, hvis der er en body til requesten.
        var body = JsonSerializer.Serialize(requestDto, _jsonOptions);
        httpRequest.Content = new StringContent(body, Encoding.UTF8, "application/json");
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<CreateKeysResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>PUT /api/Keys/Update/{id}. Access: Master key only.</summary>
    public async Task<UpdateKeysResponseDto> UpdateKeysAsync(UpdateKeysRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        if (requestDto.Name is null) throw new ArgumentException("Name skal udfyldes.", nameof(requestDto));
        if (requestDto.Name.Length > 200) throw new ArgumentException("Name må højst have 200 tegn.", nameof(requestDto));
        if (requestDto.ContactName?.Length > 200) throw new ArgumentException("ContactName må højst have 200 tegn.", nameof(requestDto));
        if (requestDto.ContactNote?.Length > 1000) throw new ArgumentException("ContactNote må højst have 1000 tegn.", nameof(requestDto));
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Keys/Update/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Put, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Serialisér JSON-body, hvis der er en body til requesten.
        var body = JsonSerializer.Serialize(requestDto, _jsonOptions);
        httpRequest.Content = new StringContent(body, Encoding.UTF8, "application/json");
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<UpdateKeysResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>DELETE /api/Keys/Delete/{id}. Access: Master key only.</summary>
    public async Task<DeleteKeysResponseDto> DeleteKeysAsync(DeleteKeysRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Keys/Delete/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Delete, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<DeleteKeysResponseDto>(httpRequest, cancellationToken, hasResponseBody: false).ConfigureAwait(false);
    }

    /// <summary>POST /api/Keys/Rollover/{id}. Access: Master key only.</summary>
    public async Task<RolloverKeysResponseDto> RolloverKeysAsync(RolloverKeysRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Keys/Rollover/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<RolloverKeysResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>GET /api/Logs/Search. Access: Master key only.</summary>
    public async Task<SearchLogsResponseDto> SearchLogsAsync(SearchLogsRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        if (requestDto.Level?.Length > 20 || requestDto.Text?.Length > 500)
            throw new ArgumentException("Level eller Text overskrider OpenAPI-grænsen.", nameof(requestDto));
        if (requestDto.Page is int page && page < 1)
            throw new ArgumentOutOfRangeException(nameof(requestDto), "Page skal være mindst 1.");
        if (requestDto.PageSize is int pageSize && (pageSize < 1 || pageSize > 500))
            throw new ArgumentOutOfRangeException(nameof(requestDto), "PageSize skal være 1-500.");
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = "api/Logs/Search";
        var query = new List<string>();
        if (requestDto.Level is not null) query.Add($"Level={Uri.EscapeDataString(requestDto.Level)}");
        if (requestDto.Text is not null) query.Add($"Text={Uri.EscapeDataString(requestDto.Text)}");
        if (requestDto.FromUtc is not null) query.Add($"FromUtc={Uri.EscapeDataString(requestDto.FromUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture))}");
        if (requestDto.ToUtc is not null) query.Add($"ToUtc={Uri.EscapeDataString(requestDto.ToUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture))}");
        if (requestDto.Page is not null) query.Add($"Page={requestDto.Page.Value.ToString(CultureInfo.InvariantCulture)}");
        if (requestDto.PageSize is not null) query.Add($"PageSize={requestDto.PageSize.Value.ToString(CultureInfo.InvariantCulture)}");
        if (query.Count > 0) endpoint += "?" + string.Join("&", query);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<SearchLogsResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>GET /api/Printers/GetAll. Access: Master key only.</summary>
    public async Task<List<GetAllPrintersResponseDto>> GetAllPrintersAsync(GetAllPrintersRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = "api/Printers/GetAll";
        var query = new List<string>();
        if (requestDto.IsActive is not null) query.Add($"IsActive={requestDto.IsActive.Value.ToString().ToLowerInvariant()}");
        if (query.Count > 0) endpoint += "?" + string.Join("&", query);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<List<GetAllPrintersResponseDto>>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>GET /api/Printers/GetById/{id}. Access: Master key only.</summary>
    public async Task<GetByIdPrintersResponseDto> GetByIdPrintersAsync(GetByIdPrintersRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Printers/GetById/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<GetByIdPrintersResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>POST /api/Printers/Register. Access: Master key only.</summary>
    public async Task<RegisterPrintersResponseDto> RegisterPrintersAsync(RegisterPrintersRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        if (requestDto.Host is null) throw new ArgumentException("Host skal udfyldes.", nameof(requestDto));
        if (requestDto.Host.Length > 255) throw new ArgumentException("Host må højst have 255 tegn.", nameof(requestDto));
        if (requestDto.Name?.Length > 200) throw new ArgumentException("Name må højst have 200 tegn.", nameof(requestDto));
        if (requestDto.Note?.Length > 1000) throw new ArgumentException("Note må højst have 1000 tegn.", nameof(requestDto));
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = "api/Printers/Register";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Serialisér JSON-body, hvis der er en body til requesten.
        var body = JsonSerializer.Serialize(requestDto, _jsonOptions);
        httpRequest.Content = new StringContent(body, Encoding.UTF8, "application/json");
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<RegisterPrintersResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>PUT /api/Printers/Update/{id}. Access: Master key only.</summary>
    public async Task<UpdatePrintersResponseDto> UpdatePrintersAsync(UpdatePrintersRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        if (requestDto.Name is { Length: < 1 or > 200 }) throw new ArgumentException("Name skal have 1-200 tegn.", nameof(requestDto));
        if (requestDto.Note?.Length > 1000) throw new ArgumentException("Note må højst have 1000 tegn.", nameof(requestDto));
        if (requestDto.Host?.Length > 255) throw new ArgumentException("Host må højst have 255 tegn.", nameof(requestDto));
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Printers/Update/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Put, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Serialisér JSON-body, hvis der er en body til requesten.
        var body = JsonSerializer.Serialize(requestDto, _jsonOptions);
        httpRequest.Content = new StringContent(body, Encoding.UTF8, "application/json");
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<UpdatePrintersResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>POST /api/Printers/Refresh/{id}. Access: Master key only.</summary>
    public async Task<RefreshPrintersResponseDto> RefreshPrintersAsync(RefreshPrintersRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Printers/Refresh/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<RefreshPrintersResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>POST /api/Printers/PrintTestPage/{id}. Access: Master key only.</summary>
    public async Task<PrintTestPagePrintersResponseDto> PrintTestPagePrintersAsync(PrintTestPagePrintersRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Printers/PrintTestPage/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<PrintTestPagePrintersResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>DELETE /api/Printers/Delete/{id}. Access: Master key only.</summary>
    public async Task<DeletePrintersResponseDto> DeletePrintersAsync(DeletePrintersRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/Printers/Delete/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Delete, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: true);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<DeletePrintersResponseDto>(httpRequest, cancellationToken, hasResponseBody: false).ConfigureAwait(false);
    }

    /// <summary>POST /api/PrintJobs/Submit. Access: All keys (the master key and issued keys).</summary>
    public async Task<SubmitPrintJobsResponseDto> SubmitPrintJobsAsync(SubmitPrintJobsRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        if (requestDto.DocumentBase64 is null) throw new ArgumentException("DocumentBase64 skal udfyldes.", nameof(requestDto));
        if (requestDto.Copies is int copies && (copies < 1 || copies > 99))
            throw new ArgumentOutOfRangeException(nameof(requestDto), "Copies skal være 1-99.");
        if (requestDto.Pages?.Length > 200) throw new ArgumentException("Pages må højst have 200 tegn.", nameof(requestDto));
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = "api/PrintJobs/Submit";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: false);
        // Serialisér JSON-body, hvis der er en body til requesten.
        var body = JsonSerializer.Serialize(requestDto, _jsonOptions);
        httpRequest.Content = new StringContent(body, Encoding.UTF8, "application/json");
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<SubmitPrintJobsResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>GET /api/PrintJobs/GetById/{id}. Access: All keys (the master key and issued keys).</summary>
    public async Task<GetByIdPrintJobsResponseDto> GetByIdPrintJobsAsync(GetByIdPrintJobsRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/PrintJobs/GetById/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: false);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<GetByIdPrintJobsResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>GET /api/PrintJobs/GetAll. Access: All keys (the master key and issued keys).</summary>
    public async Task<GetAllPrintJobsResponseDto> GetAllPrintJobsAsync(GetAllPrintJobsRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        if (requestDto.Page is int page && page < 1)
            throw new ArgumentOutOfRangeException(nameof(requestDto), "Page skal være mindst 1.");
        if (requestDto.PageSize is int pageSize && (pageSize < 1 || pageSize > 500))
            throw new ArgumentOutOfRangeException(nameof(requestDto), "PageSize skal være 1-500.");
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = "api/PrintJobs/GetAll";
        var query = new List<string>();
        if (requestDto.PrinterId is not null) query.Add($"PrinterId={requestDto.PrinterId.Value.ToString("D")}");
        if (requestDto.Status is not null) query.Add($"Status={Uri.EscapeDataString(requestDto.Status)}");
        if (requestDto.Page is not null) query.Add($"Page={requestDto.Page.Value.ToString(CultureInfo.InvariantCulture)}");
        if (requestDto.PageSize is not null) query.Add($"PageSize={requestDto.PageSize.Value.ToString(CultureInfo.InvariantCulture)}");
        if (query.Count > 0) endpoint += "?" + string.Join("&", query);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: false);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<GetAllPrintJobsResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>POST /api/PrintJobs/Cancel/{id}. Access: All keys (the master key and issued keys).</summary>
    public async Task<CancelPrintJobsResponseDto> CancelPrintJobsAsync(CancelPrintJobsRequestDto requestDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestDto);
        // Forbered HTTP-request og URL med eventuelle sti- og query-parametre.
        var endpoint = $"api/PrintJobs/Cancel/{requestDto.Id:D}";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
        // Tilføj korrekt API-nøgle efter endpointets adgangskrav.
        AddApiKey(httpRequest, masterOnly: false);
        // Send request, kontrollér status og deserialisér response; fejl giver exception.
        return await SendAsync<CancelPrintJobsResponseDto>(httpRequest, cancellationToken).ConfigureAwait(false);
    }

    // Fælles håndtering af x-api-key, så hemmeligheder aldrig logges.
    private void AddApiKey(HttpRequestMessage httpRequest, bool masterOnly)
    {
        var apiKey = masterOnly ? _masterApiKey :
            (!string.IsNullOrWhiteSpace(_apiKey) ? _apiKey : _masterApiKey);
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException(masterOnly
                ? "Print:MasterApiKey mangler i konfigurationen."
                : "Print:ApiKey eller Print:MasterApiKey mangler i konfigurationen.");

        httpRequest.Headers.Add("x-api-key", apiKey);
    }

    // Fælles kontrol af de dokumenterede HTTP-statuskoder og fejl ved JSON-respons.
    private async Task<TResponse> SendAsync<TResponse>(
        HttpRequestMessage httpRequest, CancellationToken cancellationToken,
        bool hasResponseBody = true, bool allowServiceUnavailable = false)
        where TResponse : class, new()
    {
        var started = Stopwatch.GetTimestamp();
        // Fjern query-parametre fra loggen: log-søgninger kan indeholde følsomt indhold.
        var endpoint = httpRequest.RequestUri?.OriginalString.Split('?')[0] ?? "ukendt";
        using var response = await _httpClient.SendAsync(
            httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        var elapsedMilliseconds = (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "ukendt";
        _logger.LogDebug("Print API {Method} {Endpoint}: HTTP {StatusCode}; {DurationMs} ms; Content-Type {ContentType}",
            httpRequest.Method.Method, endpoint, (int)response.StatusCode, elapsedMilliseconds, contentType);

        var acceptable = response.StatusCode == HttpStatusCode.OK ||
            (allowServiceUnavailable && response.StatusCode == HttpStatusCode.ServiceUnavailable);
        if (!acceptable)
        {
            // Body og nøgler skrives ikke i logs eller exceptions.
            _logger.LogWarning("Print API {Method} {Endpoint}: HTTP {StatusCode}; {DurationMs} ms",
                httpRequest.Method.Method, endpoint, (int)response.StatusCode, elapsedMilliseconds);
            throw new HttpRequestException(
                $"Print API {httpRequest.Method.Method} {endpoint}: HTTP {(int)response.StatusCode} " +
                $"({response.ReasonPhrase}); Content-Type {contentType}; {elapsedMilliseconds} ms.",
                inner: null, statusCode: response.StatusCode);
        }

        if (!hasResponseBody) return new TResponse();

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(responseBody))
            throw new JsonException(
                $"Print API {httpRequest.Method.Method} {endpoint}: Tom response-body ved HTTP {(int)response.StatusCode}; forventet {typeof(TResponse).Name}.");

        try
        {
            return JsonSerializer.Deserialize<TResponse>(responseBody, _jsonOptions)
                ?? throw new JsonException($"Print API returnerede JSON null; forventet {typeof(TResponse).Name}.");
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Print API {Method} {Endpoint}: ugyldig JSON i HTTP {StatusCode}; Content-Type {ContentType}",
                httpRequest.Method.Method, endpoint, (int)response.StatusCode, contentType);
            throw new JsonException(
                $"Print API {httpRequest.Method.Method} {endpoint}: Kunne ikke læse response som {typeof(TResponse).Name}; " +
                $"HTTP {(int)response.StatusCode}; Content-Type {contentType}.", ex);
        }
    }
}
