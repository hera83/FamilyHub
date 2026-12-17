using System.Net;

namespace web.Infrastructure.Http;

/// <summary>
/// Lets a generated client that only accepts 200 OK take another successful answer with a body: 201 Created and 202 Accepted
/// become 200 OK before the client reads them (body and headers untouched). The print server accepts a print job with
/// 202 Accepted although its OpenAPI says 200, so without this the printout came out, but the app said it failed.
/// The generated clients are not edited (a new version from the user replaces them), so the fix sits in front of them.
/// Every other status – also 204 No Content, which has no body to read – is left as it is.
/// </summary>
public sealed class AcceptedAsOkHandler : DelegatingHandler
{
    public AcceptedAsOkHandler()
    {
    }

    /// <summary>For tests and clients made by hand: <paramref name="innerHandler"/> sends the request.</summary>
    public AcceptedAsOkHandler(HttpMessageHandler innerHandler)
        : base(innerHandler)
    {
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (IsOkWithBody(response.StatusCode))
        {
            response.StatusCode = HttpStatusCode.OK;
            response.ReasonPhrase = "OK";
        }

        return response;
    }

    /// <summary>The successful answers with a body that a client expecting 200 OK can read as 200 OK.</summary>
    public static bool IsOkWithBody(HttpStatusCode status) => status is HttpStatusCode.Created or HttpStatusCode.Accepted;
}
