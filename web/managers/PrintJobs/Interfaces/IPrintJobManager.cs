using web.Managers.PrintJobs.Dtos;
using web.Managers.ShoppingLists.Dtos;
using web.Repositories.FamilyLists.Dtos;
using web.Repositories.Households.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.PrintJobs.Interfaces;

/// <summary>
/// Printing for every menu: makes the PDF, sends it to the family's print server and follows the job until it is printed.
/// <see cref="JobChanged"/> tells every screen when a job moves on ("Udskriver" → "Udskrevet") or needs attention
/// ("Printeren mangler papir."). Failures are thrown as <see cref="web.Managers.PrintJobs.Dtos.PrintException"/> with a short Danish message.
/// </summary>
public interface IPrintJobManager
{
    /// <summary>Raised when a job sent from Family Hub is sent, moves on or finishes. May be raised from any thread.</summary>
    event Action<PrintJob>? JobChanged;

    /// <summary>Unfinished jobs sent from Family Hub, oldest first.</summary>
    IReadOnlyList<PrintJob> ActiveJobs { get; }

    /// <summary>Jobs are being followed (<c>PrintJobWorker</c> polls only then).</summary>
    bool HasActiveJobs { get; }

    /// <summary>Address and key are set. False = no print button.</summary>
    Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default);

    /// <summary>The print server's printers and whether they answer right now (takes up to ~3 s).</summary>
    Task<PrintServerStatus> GetStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>Prints a recipe with its photo (in colour), or without one if it has none or it cannot be fetched (black and white).</summary>
    Task<PrintJob> PrintRecipeAsync(RecipeDto recipe, CancellationToken cancellationToken = default);

    /// <summary>Prints the shopping list in black and white. Crossed-out groceries are left out.</summary>
    Task<PrintJob> PrintShoppingListAsync(ShoppingList list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Prints one of the family's lists in black and white: every section with its items and sums. The screen gives the list
    /// (only a list it has opened, so a locked list only with its code) and the household's members for the names.
    /// </summary>
    Task<PrintJob> PrintFamilyListAsync(FamilyListDto list, IReadOnlyList<FamilyMemberDto> members, CancellationToken cancellationToken = default);

    /// <summary>Sends a PDF and returns the job at once (usually Queued). The document and the options are checked first.</summary>
    Task<PrintJob> PrintPdfAsync(ReadOnlyMemory<byte> pdf, PrintOptions? printOptions = null, CancellationToken cancellationToken = default);

    /// <summary>As the other <c>PrintPdfAsync</c>, reading the PDF from a stream.</summary>
    Task<PrintJob> PrintPdfAsync(Stream pdf, PrintOptions? printOptions = null, CancellationToken cancellationToken = default);

    /// <summary>The job's status now. Null if the print server no longer has it.</summary>
    Task<PrintJob?> GetJobAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Jobs sent with Family Hub's key (also from other screens and earlier days), newest first.</summary>
    Task<PrintJobPage> GetJobsAsync(PrintJobQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>Cancels a job: removed from the queue, or stopped on the printer (pages already printed stay printed).</summary>
    Task<PrintJob> CancelAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Checks every followed job once (<c>PrintJobWorker</c>). Returns whether any are still unfinished.</summary>
    Task<bool> RefreshActiveJobsAsync(CancellationToken cancellationToken = default);

    /// <summary>Waits until a job is sent (<c>PrintJobWorker</c>, when nothing is followed).</summary>
    Task WaitForJobsAsync(CancellationToken cancellationToken = default);
}
