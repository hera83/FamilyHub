using System.Net;
using System.Text.Json;
using web.Managers.PrintJobs.Dtos;

namespace web.Managers.PrintJobs.Rules;

/// <summary>
/// The print client's failures as a <see cref="PrintException"/> with a short Danish message. The client throws
/// <see cref="HttpRequestException"/> (with the status code, or without when the print server cannot be reached), <see cref="JsonException"/>,
/// <see cref="InvalidOperationException"/> (address or key missing) and, when a call takes too long, <see cref="OperationCanceledException"/>.
/// It does not pass on the print server's own explanation, so the status code and the call decide. Pure functions, unit-tested.
/// </summary>
public static class PrintErrors
{
    public const string OfflineMessage = "Printserveren kan ikke nås lige nu.";
    public const string NotConfiguredMessage = "Printeren er ikke sat op endnu.";

    /// <summary>Print:ApiKey or Print:BaseUrl is missing. The message is the family's, the keys are in the manual and services/Print/Documents.</summary>
    public static PrintException NotConfigured(Exception? innerException = null) =>
        new(HttpStatusCode.InternalServerError, PrintProblem.NotConfigured, NotConfiguredMessage, innerException: innerException);

    /// <summary>
    /// The failure as a <see cref="PrintException"/>, or null if it is not a failure of the print server: the caller cancelled
    /// (<paramref name="callerCancelled"/>) or a mistake in the code.
    /// </summary>
    /// <param name="jobUnfinished">For <see cref="PrintCall.Cancel"/>: Family Hub still follows the job, so a 409 means it is being sent right now.</param>
    public static PrintException? Translate(Exception exception, PrintCall call, bool callerCancelled, bool jobUnfinished = false) => exception switch
    {
        PrintException => null,
        HttpRequestException { StatusCode: { } status } ex => FromStatus(status, call, jobUnfinished, ex),
        HttpRequestException ex => new(HttpStatusCode.BadGateway, PrintProblem.Offline, OfflineMessage, innerException: ex),

        // Print:RequestTimeoutSeconds decides how long a call may take (three times as long when a document is sent).
        OperationCanceledException ex when !callerCancelled => new(HttpStatusCode.GatewayTimeout, PrintProblem.Offline, OfflineMessage, innerException: ex),
        JsonException ex => new(HttpStatusCode.BadGateway, PrintProblem.Failed, "Printserveren svarede med noget uventet.", innerException: ex),

        // The client checks the address and the key when it is created and on every call.
        InvalidOperationException ex when ex is not ObjectDisposedException => NotConfigured(ex),
        _ => null,
    };

    /// <summary>A failed answer. 401 is about the app's own key, so it is not passed on as 401.</summary>
    public static PrintException FromStatus(HttpStatusCode status, PrintCall call, bool jobUnfinished = false, Exception? innerException = null)
    {
        PrintException Fail(HttpStatusCode answer, PrintProblem problem, string message) => new(answer, problem, message, status, innerException);

        return status switch
        {
            HttpStatusCode.Unauthorized => Fail(HttpStatusCode.BadGateway, PrintProblem.Unauthorized, "Printserveren afviste nøglen."),
            HttpStatusCode.Forbidden => Fail(HttpStatusCode.Forbidden, PrintProblem.Unauthorized, "Printserveren afviste nøglen."),
            HttpStatusCode.NotFound when call == PrintCall.Submit => Fail(status, PrintProblem.NotFound, "Printeren findes ikke på printserveren."),
            HttpStatusCode.NotFound => Fail(status, PrintProblem.NotFound, "Udskriften findes ikke længere."),
            HttpStatusCode.Conflict when call == PrintCall.Submit => Fail(status, PrintProblem.Conflict, "Printeren er slået fra på printserveren."),
            HttpStatusCode.Conflict when call == PrintCall.Cancel && jobUnfinished =>
                Fail(status, PrintProblem.Conflict, "Udskriften sendes til printeren lige nu. Prøv igen om lidt."),
            HttpStatusCode.Conflict => Fail(status, PrintProblem.Conflict, "Udskriften er allerede færdig."),
            HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity or HttpStatusCode.RequestEntityTooLarge =>
                Fail(status, PrintProblem.Invalid, "Printeren kan ikke udskrive dokumentet."),
            HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout =>
                Fail(status, PrintProblem.PrinterUnavailable, "Printeren svarer ikke."),
            _ => Fail(status, PrintProblem.Failed, "Printserveren svarede med en fejl."),
        };
    }
}
