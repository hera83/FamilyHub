using Microsoft.AspNetCore.Diagnostics;
using web.Managers.PrintJobs.Dtos;
using web.Managers.Recipes.Dtos;
using web.Services.ClaimForm;
using web.Services.Dexcom;
using web.Services.Google;
using web.Services.RecipeBook;
using web.Services.SchoolCalendar;

namespace web.Infrastructure.ErrorHandling;

/// <summary>
/// The only place unhandled exceptions in an HTTP request are logged. The page then shows the error page (/Error)
/// from UseExceptionHandler. Errors inside a Blazor circuit never get here: ErrorBoundary, HubButton and Toasts.TryAsync handle them.
/// </summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var statusCode = exception switch
        {
            // One line per service with its own exception (services.md rule 14). Mambeno and the printer have generated clients,
            // so their exceptions are made by the managers (managers/Recipes/Rules/MambenoErrors, managers/PrintJobs/Rules/PrintErrors).
            GoogleException ex => (int)ex.StatusCode,
            SchoolCalendarException ex => (int)ex.StatusCode,
            RecipeBookException ex => (int)ex.StatusCode,
            MambenoException ex => (int)ex.StatusCode,
            PrintException ex => (int)ex.StatusCode,
            DexcomException ex => (int)ex.StatusCode,
            ClaimFormException ex => (int)ex.StatusCode,
            _ => StatusCodes.Status500InternalServerError
        };

        // Request.Path has already been rewritten to /Error. The original path is in the feature.
        var path = httpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path ?? httpContext.Request.Path.Value;

        // The reference is in the message, so the one on the error page can be found in log.db and in the console.
        logger.Log(statusCode >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Warning,
            exception, "Unhandled exception while processing {Method} {Path} (reference {Reference})",
            httpContext.Request.Method, path, ErrorReference.For(httpContext));

        httpContext.Response.StatusCode = statusCode;

        // The page always gets the error page from UseExceptionHandler.
        return ValueTask.FromResult(false);
    }
}
