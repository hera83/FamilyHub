using System.Diagnostics;

namespace web.Infrastructure.ErrorHandling;

/// <summary>The reference the error page shows and GlobalExceptionHandler writes in the log, so the two always match.</summary>
public static class ErrorReference
{
    public static string For(HttpContext? httpContext) =>
        Activity.Current?.Id ?? httpContext?.TraceIdentifier ?? string.Empty;
}
