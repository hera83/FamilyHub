using System.Text.Json;
using web.Services.OpenAIService.Dtos;

namespace web.Services.OpenAIService.Interfaces;

public interface IOpenAIService
{
    Task<ListResponse<ModelDto>> GetModelsAsync(CancellationToken cancellationToken = default);
    Task<ModelDto> GetModelAsync(string id, CancellationToken cancellationToken = default);
    Task<DeleteResponse> DeleteModelAsync(string id, CancellationToken cancellationToken = default);
    Task<ResponsesResponse> GetResponseAsync(string id, CancellationToken cancellationToken = default);
    Task<DeleteResponse> DeleteResponseAsync(string id, CancellationToken cancellationToken = default);
    Task<ResponsesResponse> CancelResponseAsync(string id, CancellationToken cancellationToken = default);
    Task<ListResponse<JsonElement>> GetResponseInputItemsAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default);
    Task<ListResponse<FileDto>> GetFilesAsync(int? limit = null, string? after = null, string? purpose = null, CancellationToken cancellationToken = default);
    Task<FileDto> GetFileAsync(string id, CancellationToken cancellationToken = default);
    Task<DeleteResponse> DeleteFileAsync(string id, CancellationToken cancellationToken = default);
    Task<ApiBinary> DownloadFileAsync(string id, CancellationToken cancellationToken = default);
    Task<BatchDto> CreateBatchAsync(BatchRequest request, CancellationToken cancellationToken = default);
    Task<BatchDto> GetBatchAsync(string id, CancellationToken cancellationToken = default);
    Task<ListResponse<BatchDto>> GetBatchesAsync(int? limit = null, string? after = null, CancellationToken cancellationToken = default);
    Task<BatchDto> CancelBatchAsync(string id, CancellationToken cancellationToken = default);
    Task<ConversationDto> CreateConversationAsync(ConversationRequest request, CancellationToken cancellationToken = default);
    Task<ConversationDto> GetConversationAsync(string id, CancellationToken cancellationToken = default);
    Task<ConversationDto> UpdateConversationAsync(string id, Dictionary<string, string> metadata, CancellationToken cancellationToken = default);
    Task<DeleteResponse> DeleteConversationAsync(string id, CancellationToken cancellationToken = default);
    Task<ListResponse<JsonElement>> CreateConversationItemsAsync(string id, object items, CancellationToken cancellationToken = default);
    Task<ListResponse<JsonElement>> GetConversationItemsAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default);
    Task<JsonElement> GetConversationItemAsync(string id, string itemId, CancellationToken cancellationToken = default);
    Task<ConversationDto> DeleteConversationItemAsync(string id, string itemId, CancellationToken cancellationToken = default);
    Task<VectorStoreDto> CreateVectorStoreAsync(VectorStoreRequest request, CancellationToken cancellationToken = default);
    Task<ListResponse<VectorStoreDto>> GetVectorStoresAsync(int? limit = null, string? after = null, CancellationToken cancellationToken = default);
    Task<VectorStoreDto> GetVectorStoreAsync(string id, CancellationToken cancellationToken = default);
    Task<VectorStoreDto> UpdateVectorStoreAsync(string id, object changes, CancellationToken cancellationToken = default);
    Task<DeleteResponse> DeleteVectorStoreAsync(string id, CancellationToken cancellationToken = default);
    Task<ListResponse<VectorStoreSearchResult>> SearchVectorStoreAsync(string id, VectorStoreSearchRequest request, CancellationToken cancellationToken = default);
    Task<VectorStoreFileDto> AddVectorStoreFileAsync(string id, string fileId, object? attributes = null, CancellationToken cancellationToken = default);
    Task<ListResponse<VectorStoreFileDto>> GetVectorStoreFilesAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default);
    Task<VectorStoreFileDto> GetVectorStoreFileAsync(string id, string fileId, CancellationToken cancellationToken = default);
    Task<DeleteResponse> DeleteVectorStoreFileAsync(string id, string fileId, CancellationToken cancellationToken = default);
    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    Task<FineTuningJob> CreateFineTuningJobAsync(FineTuningRequest request, CancellationToken cancellationToken = default);
    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    Task<ListResponse<FineTuningJob>> GetFineTuningJobsAsync(int? limit = null, string? after = null, CancellationToken cancellationToken = default);
    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    Task<FineTuningJob> GetFineTuningJobAsync(string id, CancellationToken cancellationToken = default);
    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    Task<FineTuningJob> CancelFineTuningJobAsync(string id, CancellationToken cancellationToken = default);
    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    Task<ListResponse<JsonElement>> GetFineTuningEventsAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default);
    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    Task<ListResponse<JsonElement>> GetFineTuningCheckpointsAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default);
    Task CopyFileToAsync(string id, Stream destination, CancellationToken cancellationToken = default);
    Task<AudioResponse> TranscribeAsync(AudioRequest request, CancellationToken cancellationToken = default);
    Task<AudioResponse> TranslateAudioAsync(AudioRequest request, CancellationToken cancellationToken = default);
    Task<ApiBinary> TranscribeRawAsync(AudioRequest request, CancellationToken cancellationToken = default);
    Task<ApiBinary> TranslateRawAsync(AudioRequest request, CancellationToken cancellationToken = default);
    Task<ImageResponse> EditImagesAsync(ImageEditRequest request, CancellationToken cancellationToken = default);
    Task<FileDto> UploadFileAsync(ApiFile file, string purpose, CancellationToken cancellationToken = default);
    Task<T> SendAsync<T>(HttpMethod method, string endpoint, object? body = null, CancellationToken cancellationToken = default);
    Task<ApiBinary> SendBinaryAsync(HttpMethod method, string endpoint, object? body = null, CancellationToken cancellationToken = default);
    Task<T> SendMultipartAsync<T>(string endpoint, MultipartFormDataContent form, CancellationToken cancellationToken = default);
    Task<ApiBinary> SendMultipartBinaryAsync(string endpoint, MultipartFormDataContent form, CancellationToken cancellationToken = default);
    Task CopyBinaryToAsync(HttpMethod method, string endpoint, Stream destination, object? body = null, CancellationToken cancellationToken = default);
    IAsyncEnumerable<ApiStreamEvent> StreamAsync(string endpoint, object body, CancellationToken cancellationToken = default);
    Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default);
    Task<string> AskAsync(string prompt, string? systemPrompt = null, string? model = null, CancellationToken cancellationToken = default);
    Task<T> AskJsonAsync<T>(string prompt, string? systemPrompt = null, string? model = null, JsonSchemaDto? schema = null, CancellationToken cancellationToken = default);
    IAsyncEnumerable<ChatResponse> StreamChatAsync(ChatRequest request, CancellationToken cancellationToken = default);
    IAsyncEnumerable<string> StreamTextAsync(ChatRequest request, CancellationToken cancellationToken = default);
    Task<CompletionResponse> CompleteAsync(CompletionRequest request, CancellationToken cancellationToken = default);
    IAsyncEnumerable<CompletionResponse> StreamCompletionAsync(CompletionRequest request, CancellationToken cancellationToken = default);
    Task<ResponsesResponse> CreateResponseAsync(ResponsesRequest request, CancellationToken cancellationToken = default);
    IAsyncEnumerable<ResponsesStreamEvent> StreamResponseAsync(ResponsesRequest request, CancellationToken cancellationToken = default);
    Task<EmbeddingResponse> CreateEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default);
    Task<float[]> EmbedAsync(string input, string? model = null, CancellationToken cancellationToken = default);
    Task<ModerationResponse> ModerateAsync(ModerationRequest request, CancellationToken cancellationToken = default);
    Task<ImageResponse> GenerateImagesAsync(ImageRequest request, CancellationToken cancellationToken = default);
    IAsyncEnumerable<ApiStreamEvent> StreamImagesAsync(ImageRequest request, CancellationToken cancellationToken = default);
    Task<ApiBinary> GenerateSpeechAsync(SpeechRequest request, CancellationToken cancellationToken = default);
    Task CopySpeechToAsync(SpeechRequest request, Stream destination, CancellationToken cancellationToken = default);
    IAsyncEnumerable<ApiStreamEvent> StreamSpeechEventsAsync(SpeechRequest request, CancellationToken cancellationToken = default);
    Task<ConnectionResult> TestConnectionAsync(CancellationToken cancellationToken = default);
}
