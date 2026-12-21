using System.Net;
namespace web.Services.OpenAIService.Exceptions;

public sealed class OpenAIApiException : HttpRequestException
{
    internal OpenAIApiException(HttpStatusCode status, string endpoint, string? requestId,
        string? errorBody, TimeSpan? retryAfter, string? errorCode)
        : base($"OpenAI-compatible API returned HTTP {(int)status} ({status}) for {endpoint}.", null, status)
    {
        Endpoint = endpoint;
        RequestId = requestId;
        ErrorBody = errorBody;
        RetryAfter = retryAfter;
        ErrorCode = errorCode;
    }

    public string Endpoint { get; }
    public string? RequestId { get; }
    /// <summary>May contain sensitive provider data. Do not write to production logs.</summary>
    public string? ErrorBody { get; }
    public string? ErrorCode { get; }
    public TimeSpan? RetryAfter { get; }
    public bool IsRateLimited => StatusCode == HttpStatusCode.TooManyRequests;
    public bool MayBeUnsupported => StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented;
}

public sealed class OpenAIProtocolException(string message, Exception? inner = null) : Exception(message, inner) { }
