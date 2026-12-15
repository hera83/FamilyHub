using Microsoft.AspNetCore.Diagnostics;

namespace web.Infrastructure.ErrorHandling;

/// <summary>
/// The only place unhandled exceptions in an HTTP request are logged. The page then shows the error page (/Error)
/// from UseExceptionHandler. Errors inside a Blazor circuit never get here: ErrorBoundary, HubButton and Toasts.TryAsync handle them.
/// </summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Request.Path has already been rewritten to /Error. The original path is in the feature.
        var path = httpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path ?? httpContext.Request.Path.Value;

        // The reference is in the message, so the one on the error page can be found in log.db and in the console.
        logger.LogError(exception, "Unhandled exception while processing {Method} {Path} (reference {Reference})",
            httpContext.Request.Method, path, ErrorReference.For(httpContext));

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        // The page always gets the error page from UseExceptionHandler.
        return ValueTask.FromResult(false);
    }
}
