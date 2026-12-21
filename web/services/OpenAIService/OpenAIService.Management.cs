using System.Text.Json;
using web.Services.OpenAIService.Dtos;

namespace web.Services.OpenAIService;

public sealed partial class OpenAIService
{
    public Task<ListResponse<ModelDto>> GetModelsAsync(CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<ModelDto>>(HttpMethod.Get, "models", null, cancellationToken);

    public Task<ModelDto> GetModelAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<ModelDto>(HttpMethod.Get, $"models/{Segment(id)}", null, cancellationToken);

    public Task<DeleteResponse> DeleteModelAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<DeleteResponse>(HttpMethod.Delete, $"models/{Segment(id)}", null, cancellationToken);

    public Task<ResponsesResponse> GetResponseAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<ResponsesResponse>(HttpMethod.Get, $"responses/{Segment(id)}", null, cancellationToken);

    public Task<DeleteResponse> DeleteResponseAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<DeleteResponse>(HttpMethod.Delete, $"responses/{Segment(id)}", null, cancellationToken);

    public Task<ResponsesResponse> CancelResponseAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<ResponsesResponse>(HttpMethod.Post, $"responses/{Segment(id)}/cancel", null, cancellationToken);

    public Task<ListResponse<JsonElement>> GetResponseInputItemsAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<JsonElement>>(HttpMethod.Get, Page($"responses/{Segment(id)}/input_items", limit, after), null, cancellationToken);

    public Task<ListResponse<FileDto>> GetFilesAsync(int? limit = null, string? after = null, string? purpose = null, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<FileDto>>(HttpMethod.Get, Page("files", limit, after, purpose), null, cancellationToken);

    public Task<FileDto> GetFileAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<FileDto>(HttpMethod.Get, $"files/{Segment(id)}", null, cancellationToken);

    public Task<DeleteResponse> DeleteFileAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<DeleteResponse>(HttpMethod.Delete, $"files/{Segment(id)}", null, cancellationToken);

    public Task<ApiBinary> DownloadFileAsync(string id, CancellationToken cancellationToken = default)
        => SendBinaryAsync(HttpMethod.Get, $"files/{Segment(id)}/content", null, cancellationToken);

    public Task<BatchDto> CreateBatchAsync(BatchRequest request, CancellationToken cancellationToken = default)
        => SendAsync<BatchDto>(HttpMethod.Post, "batches", request, cancellationToken);

    public Task<BatchDto> GetBatchAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<BatchDto>(HttpMethod.Get, $"batches/{Segment(id)}", null, cancellationToken);

    public Task<ListResponse<BatchDto>> GetBatchesAsync(int? limit = null, string? after = null, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<BatchDto>>(HttpMethod.Get, Page("batches", limit, after), null, cancellationToken);

    public Task<BatchDto> CancelBatchAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<BatchDto>(HttpMethod.Post, $"batches/{Segment(id)}/cancel", null, cancellationToken);

    public Task<ConversationDto> CreateConversationAsync(ConversationRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ConversationDto>(HttpMethod.Post, "conversations", request, cancellationToken);

    public Task<ConversationDto> GetConversationAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<ConversationDto>(HttpMethod.Get, $"conversations/{Segment(id)}", null, cancellationToken);

    public Task<ConversationDto> UpdateConversationAsync(string id, Dictionary<string, string> metadata, CancellationToken cancellationToken = default)
        => SendAsync<ConversationDto>(HttpMethod.Post, $"conversations/{Segment(id)}", new { metadata }, cancellationToken);

    public Task<DeleteResponse> DeleteConversationAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<DeleteResponse>(HttpMethod.Delete, $"conversations/{Segment(id)}", null, cancellationToken);

    public Task<ListResponse<JsonElement>> CreateConversationItemsAsync(string id, object items, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<JsonElement>>(HttpMethod.Post, $"conversations/{Segment(id)}/items", new { items }, cancellationToken);

    public Task<ListResponse<JsonElement>> GetConversationItemsAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<JsonElement>>(HttpMethod.Get, Page($"conversations/{Segment(id)}/items", limit, after), null, cancellationToken);

    public Task<JsonElement> GetConversationItemAsync(string id, string itemId, CancellationToken cancellationToken = default)
        => SendAsync<JsonElement>(HttpMethod.Get, $"conversations/{Segment(id)}/items/{Segment(itemId)}", null, cancellationToken);

    public Task<ConversationDto> DeleteConversationItemAsync(string id, string itemId, CancellationToken cancellationToken = default)
        => SendAsync<ConversationDto>(HttpMethod.Delete, $"conversations/{Segment(id)}/items/{Segment(itemId)}", null, cancellationToken);

    public Task<VectorStoreDto> CreateVectorStoreAsync(VectorStoreRequest request, CancellationToken cancellationToken = default)
        => SendAsync<VectorStoreDto>(HttpMethod.Post, "vector_stores", request, cancellationToken);

    public Task<ListResponse<VectorStoreDto>> GetVectorStoresAsync(int? limit = null, string? after = null, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<VectorStoreDto>>(HttpMethod.Get, Page("vector_stores", limit, after), null, cancellationToken);

    public Task<VectorStoreDto> GetVectorStoreAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<VectorStoreDto>(HttpMethod.Get, $"vector_stores/{Segment(id)}", null, cancellationToken);

    public Task<VectorStoreDto> UpdateVectorStoreAsync(string id, object changes, CancellationToken cancellationToken = default)
        => SendAsync<VectorStoreDto>(HttpMethod.Post, $"vector_stores/{Segment(id)}", changes, cancellationToken);

    public Task<DeleteResponse> DeleteVectorStoreAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<DeleteResponse>(HttpMethod.Delete, $"vector_stores/{Segment(id)}", null, cancellationToken);

    public Task<ListResponse<VectorStoreSearchResult>> SearchVectorStoreAsync(string id, VectorStoreSearchRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<VectorStoreSearchResult>>(HttpMethod.Post, $"vector_stores/{Segment(id)}/search", request, cancellationToken);

    public Task<VectorStoreFileDto> AddVectorStoreFileAsync(string id, string fileId, object? attributes = null, CancellationToken cancellationToken = default)
        => SendAsync<VectorStoreFileDto>(HttpMethod.Post, $"vector_stores/{Segment(id)}/files", new { file_id = fileId, attributes }, cancellationToken);

    public Task<ListResponse<VectorStoreFileDto>> GetVectorStoreFilesAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<VectorStoreFileDto>>(HttpMethod.Get, Page($"vector_stores/{Segment(id)}/files", limit, after), null, cancellationToken);

    public Task<VectorStoreFileDto> GetVectorStoreFileAsync(string id, string fileId, CancellationToken cancellationToken = default)
        => SendAsync<VectorStoreFileDto>(HttpMethod.Get, $"vector_stores/{Segment(id)}/files/{Segment(fileId)}", null, cancellationToken);

    public Task<DeleteResponse> DeleteVectorStoreFileAsync(string id, string fileId, CancellationToken cancellationToken = default)
        => SendAsync<DeleteResponse>(HttpMethod.Delete, $"vector_stores/{Segment(id)}/files/{Segment(fileId)}", null, cancellationToken);

    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    public Task<FineTuningJob> CreateFineTuningJobAsync(FineTuningRequest request, CancellationToken cancellationToken = default)
        => SendAsync<FineTuningJob>(HttpMethod.Post, "fine_tuning/jobs", request with { Model = Model(request.Model) }, cancellationToken);

    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    public Task<ListResponse<FineTuningJob>> GetFineTuningJobsAsync(int? limit = null, string? after = null, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<FineTuningJob>>(HttpMethod.Get, Page("fine_tuning/jobs", limit, after), null, cancellationToken);

    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    public Task<FineTuningJob> GetFineTuningJobAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<FineTuningJob>(HttpMethod.Get, $"fine_tuning/jobs/{Segment(id)}", null, cancellationToken);

    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    public Task<FineTuningJob> CancelFineTuningJobAsync(string id, CancellationToken cancellationToken = default)
        => SendAsync<FineTuningJob>(HttpMethod.Post, $"fine_tuning/jobs/{Segment(id)}/cancel", null, cancellationToken);

    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    public Task<ListResponse<JsonElement>> GetFineTuningEventsAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<JsonElement>>(HttpMethod.Get, Page($"fine_tuning/jobs/{Segment(id)}/events", limit, after), null, cancellationToken);

    [Obsolete("Legacy endpoint: availability depends on the provider; OpenAI fine-tuning shutdown announced for December 2026.")]
    public Task<ListResponse<JsonElement>> GetFineTuningCheckpointsAsync(string id, int? limit = null, string? after = null, CancellationToken cancellationToken = default)
        => SendAsync<ListResponse<JsonElement>>(HttpMethod.Get, Page($"fine_tuning/jobs/{Segment(id)}/checkpoints", limit, after), null, cancellationToken);

    public Task CopyFileToAsync(string id, Stream destination, CancellationToken cancellationToken = default)
        => CopyBinaryToAsync(HttpMethod.Get, $"files/{Segment(id)}/content", destination, null, cancellationToken);
}
