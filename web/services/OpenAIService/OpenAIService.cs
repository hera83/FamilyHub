using System.Runtime.CompilerServices;
using System.Text.Json;
using web.Services.OpenAIService.Dtos;
using web.Services.OpenAIService.Exceptions;

namespace web.Services.OpenAIService;

public sealed partial class OpenAIService
{
    public Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendAsync<ChatResponse>(HttpMethod.Post, "chat/completions",
            request with { Model = Model(request.Model), Stream = false, StreamOptions = null }, cancellationToken);
    }

    public async Task<string> AskAsync(string prompt, string? systemPrompt = null, string? model = null,
        CancellationToken cancellationToken = default)
    {
        List<ChatMessage> messages = [];
        if (!string.IsNullOrWhiteSpace(systemPrompt)) messages.Add(ChatMessage.System(systemPrompt));
        messages.Add(ChatMessage.User(prompt));
        var answer = await ChatAsync(new ChatRequest { Model = model, Messages = messages }, cancellationToken);
        return answer.Text ?? throw new OpenAIProtocolException("Chat response contained no text. Use ChatAsync to inspect tools, refusal or other fields.");
    }

    public async Task<T> AskJsonAsync<T>(string prompt, string? systemPrompt = null, string? model = null,
        JsonSchemaDto? schema = null, CancellationToken cancellationToken = default)
    {
        var instruction = (string.IsNullOrWhiteSpace(systemPrompt) ? "" : systemPrompt + "\n") + "Return valid JSON only.";
        var result = await ChatAsync(new ChatRequest
        {
            Model = model,
            Messages = [ChatMessage.System(instruction), ChatMessage.User(prompt)],
            ResponseFormat = schema is null ? new() { Type = "json_object" } :
                new() { Type = "json_schema", JsonSchema = schema }
        }, cancellationToken);
        if (result.Text is null) throw new OpenAIProtocolException("Chat response contained no JSON text.");
        try
        {
            return JsonSerializer.Deserialize<T>(result.Text, OpenAIJson.Options)
                ?? throw new OpenAIProtocolException("Model returned null JSON.");
        }
        catch (JsonException ex) { throw new OpenAIProtocolException("Model returned malformed or incompatible JSON.", ex); }
    }

    public async IAsyncEnumerable<ChatResponse> StreamChatAsync(ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await foreach (var sse in StreamAsync("chat/completions",
            request with { Model = Model(request.Model), Stream = true }, cancellationToken))
        {
            if (sse.IsDone) yield break;
            yield return ParseStream<ChatResponse>(sse);
        }
    }

    public async IAsyncEnumerable<string> StreamTextAsync(ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var chunk in StreamChatAsync(request, cancellationToken))
            foreach (var choice in chunk.Choices.Where(c => c.Index is null or 0))
                if (choice.Delta?.Text is { Length: > 0 } text) yield return text;
    }

    public Task<CompletionResponse> CompleteAsync(CompletionRequest request, CancellationToken cancellationToken = default)
        => SendAsync<CompletionResponse>(HttpMethod.Post, "completions",
            request with { Model = Model(request.Model), Stream = false }, cancellationToken);

    public async IAsyncEnumerable<CompletionResponse> StreamCompletionAsync(CompletionRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var sse in StreamAsync("completions",
            request with { Model = Model(request.Model), Stream = true }, cancellationToken))
        {
            if (sse.IsDone) yield break;
            yield return ParseStream<CompletionResponse>(sse);
        }
    }

    public Task<ResponsesResponse> CreateResponseAsync(ResponsesRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ResponsesResponse>(HttpMethod.Post, "responses",
            request with { Model = Model(request.Model), Stream = false }, cancellationToken);

    public async IAsyncEnumerable<ResponsesStreamEvent> StreamResponseAsync(ResponsesRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var sse in StreamAsync("responses",
            request with { Model = Model(request.Model), Stream = true }, cancellationToken))
        {
            if (sse.IsDone) yield break;
            yield return ParseStream<ResponsesStreamEvent>(sse);
        }
    }

    public Task<EmbeddingResponse> CreateEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
        => SendAsync<EmbeddingResponse>(HttpMethod.Post, "embeddings",
            request with { Model = Model(request.Model, _options.EmbeddingModel) }, cancellationToken);

    public async Task<float[]> EmbedAsync(string input, string? model = null, CancellationToken cancellationToken = default)
    {
        var response = await CreateEmbeddingsAsync(new() { Model = model, Input = input, EncodingFormat = "float" }, cancellationToken);
        return response.Data.FirstOrDefault()?.GetVector() ??
            throw new OpenAIProtocolException("No embedding was returned.");
    }

    public Task<ModerationResponse> ModerateAsync(ModerationRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ModerationResponse>(HttpMethod.Post, "moderations",
            request with { Model = Model(request.Model, _options.ModerationModel) }, cancellationToken);

    public Task<ImageResponse> GenerateImagesAsync(ImageRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ImageResponse>(HttpMethod.Post, "images/generations",
            request with { Model = Model(request.Model, _options.ImageModel), Stream = false }, cancellationToken);

    public IAsyncEnumerable<ApiStreamEvent> StreamImagesAsync(ImageRequest request, CancellationToken cancellationToken = default)
        => StreamAsync("images/generations",
            request with { Model = Model(request.Model, _options.ImageModel), Stream = true }, cancellationToken);

    public Task<ApiBinary> GenerateSpeechAsync(SpeechRequest request, CancellationToken cancellationToken = default)
        => SendBinaryAsync(HttpMethod.Post, "audio/speech",
            request with { Model = Model(request.Model, _options.SpeechModel), StreamFormat = null }, cancellationToken);

    public Task CopySpeechToAsync(SpeechRequest request, Stream destination, CancellationToken cancellationToken = default)
        => CopyBinaryToAsync(HttpMethod.Post, "audio/speech", destination,
            request with { Model = Model(request.Model, _options.SpeechModel), StreamFormat = null }, cancellationToken);

    public IAsyncEnumerable<ApiStreamEvent> StreamSpeechEventsAsync(SpeechRequest request, CancellationToken cancellationToken = default)
        => StreamAsync("audio/speech",
            request with { Model = Model(request.Model, _options.SpeechModel), StreamFormat = "sse" }, cancellationToken);

    public async Task<ConnectionResult> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var models = await GetModelsAsync(cancellationToken);
            return new(true, null, models.Data.Count, models.Data.Any(m => m.Id == _options.Model), null);
        }
        catch (OpenAIApiException ex)
        {
            return new(false, (int?)ex.StatusCode, 0, null,
                ex.MayBeUnsupported ? "The models endpoint may be unsupported, or the URL may be incorrect." : ex.Message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(false, null, 0, null, "Connection timed out.");
        }
        catch (HttpRequestException)
        {
            return new(false, null, 0, null, "Connection failed (network, DNS or TLS).");
        }
        catch (OpenAIProtocolException ex)
        {
            return new(false, null, 0, null, ex.Message);
        }
    }

    // List query builder: parameter names are fixed and values are escaped.
    private static string Page(string endpoint, int? limit = null, string? after = null, string? purpose = null)
    {
        if (limit is <= 0) throw new ArgumentOutOfRangeException(nameof(limit));
        var query = new List<string>();
        if (limit.HasValue) query.Add("limit=" + limit.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (after is not null) query.Add("after=" + Uri.EscapeDataString(after));
        if (purpose is not null) query.Add("purpose=" + Uri.EscapeDataString(purpose));
        return query.Count == 0 ? endpoint : endpoint + "?" + string.Join("&", query);
    }
}
