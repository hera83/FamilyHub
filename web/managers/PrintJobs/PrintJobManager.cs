using System.Net;
using web.Infrastructure.Time;
using web.Managers.PrintJobs.Dtos;
using web.Managers.PrintJobs.Interfaces;
using web.Managers.PrintJobs.Pdf;
using web.Managers.PrintJobs.Rules;
using web.Managers.Recipes.Rules;
using web.Managers.ShoppingLists.Dtos;
using web.Repositories.FamilyLists.Dtos;
using web.Repositories.Households.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;
using web.Services.Print;
using web.Services.Print.Interfaces;
using web.Services.RecipeBook;
using web.Services.RecipeBook.Interfaces;

namespace web.Managers.PrintJobs;

/// <summary>
/// Printing for every menu (see <see cref="IPrintJobManager"/>). The jobs are followed in memory only, for at most
/// <see cref="FollowFor"/>: they live on the print server. Logs what goes wrong with the print server, which the service does not.
/// </summary>
public sealed class PrintJobManager(
    IPrintService print,
    IRecipeBookService recipeBook,
    IHubClock clock,
    TimeProvider time,
    ILogger<PrintJobManager> logger) : IPrintJobManager
{
    /// <summary>How often unfinished jobs are checked. The print server itself checks the printer every 5 s.</summary>
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(3);

    /// <summary>A job still unfinished after this long is no longer followed (the print server retries for ~15 min).</summary>
    public static readonly TimeSpan FollowFor = TimeSpan.FromHours(1);

    private readonly Lock gate = new();
    private readonly Dictionary<Guid, (PrintJob Job, DateTimeOffset Since)> active = [];
    private readonly SemaphoreSlim jobAdded = new(0);

    public event Action<PrintJob>? JobChanged;

    public IReadOnlyList<PrintJob> ActiveJobs
    {
        get
        {
            lock (gate)
            {
                return [.. active.Values.Select(a => a.Job).OrderBy(j => j.CreatedAt)];
            }
        }
    }

    public bool HasActiveJobs
    {
        get
        {
            lock (gate)
            {
                return active.Count > 0;
            }
        }
    }

    public Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default) => print.IsConfiguredAsync(cancellationToken);

    public async Task<PrintServerStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var health = await CallAsync("GET /Health", () => print.GetHealthAsync(cancellationToken));
        return PrintMapping.ToStatus(health, time.GetUtcNow());
    }

    public async Task<PrintJob> PrintRecipeAsync(RecipeDto recipe, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        await EnsureConfiguredAsync(cancellationToken);

        var photo = await TryDownloadPhotoAsync(recipe, cancellationToken);
        var today = clock.Today;

        // Laying out and compressing the photo takes a moment: not on the screen's thread.
        var pdf = await Task.Run(() => RecipePdf.Create(recipe, photo, today), cancellationToken);
        logger.LogInformation("Printing recipe {RecipeId} '{Title}' ({Bytes} bytes)", recipe.Id, recipe.Title, pdf.Length);

        return await PrintPdfAsync(pdf, new PrintOptions { Color = photo is not null }, cancellationToken);
    }

    public async Task<PrintJob> PrintShoppingListAsync(ShoppingList list, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);
        await EnsureConfiguredAsync(cancellationToken);

        var today = clock.Today;
        var pdf = await Task.Run(() => ShoppingListPdf.Create(list, today), cancellationToken);
        logger.LogInformation("Printing the shopping list for the week of {Monday} ({Lines} lines, {Bytes} bytes)",
            list.Week, ShoppingListPdf.LinesToPrint(list).Count, pdf.Length);

        return await PrintPdfAsync(pdf, new PrintOptions { Color = false }, cancellationToken);
    }

    public async Task<PrintJob> PrintFamilyListAsync(FamilyListDto list, IReadOnlyList<FamilyMemberDto> members, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(members);
        await EnsureConfiguredAsync(cancellationToken);

        var today = clock.Today;
        var pdf = await Task.Run(() => FamilyListPdf.Create(list, members, today), cancellationToken);

        // Never the list's name or content: a list can be a secret (the gifts).
        logger.LogInformation("Printing list {ListId} ({Sections} sections, {Items} items, {Bytes} bytes)",
            list.Id, list.Sections.Count, list.Sections.Sum(s => s.Items.Count), pdf.Length);

        return await PrintPdfAsync(pdf, new PrintOptions { Color = false }, cancellationToken);
    }

    public async Task<PrintJob> PrintPdfAsync(ReadOnlyMemory<byte> pdf, PrintOptions? printOptions = null, CancellationToken cancellationToken = default)
    {
        printOptions ??= PrintOptions.Default;
        await EnsureConfiguredAsync(cancellationToken);

        if (PrintValidation.Validate(pdf.Span, printOptions) is { } problem)
        {
            throw new PrintException(HttpStatusCode.BadRequest, PrintProblem.Invalid, problem);
        }

        var printerId = printOptions.PrinterId ?? await print.GetConfiguredPrinterIdAsync(cancellationToken) ?? await FindOnlyPrinterAsync(cancellationToken);
        var request = PrintMapping.ToRequest(printerId, pdf.Span, printOptions);
        var job = PrintMapping.ToJob(await CallAsync("POST /Print/Submit", () => print.SubmitAsync(request, cancellationToken)));
        logger.LogInformation("Print job {JobId} sent to printer {PrinterId}: {Pages} page(s) × {Copies}", job.Id, printerId, job.PagesToPrint, job.Copies);

        Follow(job);
        return job;
    }

    public async Task<PrintJob> PrintPdfAsync(Stream pdf, PrintOptions? printOptions = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        if (pdf.CanSeek && pdf.Length - pdf.Position > PrintValidation.MaxDocumentBytes)
        {
            throw new PrintException(HttpStatusCode.BadRequest, PrintProblem.Invalid, "Dokumentet er for stort til printeren (højst 75 MB).");
        }

        using var buffer = new MemoryStream();
        await pdf.CopyToAsync(buffer, cancellationToken);
        return await PrintPdfAsync(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), printOptions, cancellationToken);
    }

    public async Task<PrintJob?> GetJobAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dto = await CallAsync("GET /Print/GetStatus", () => print.GetJobAsync(id, cancellationToken));
        if (dto is null)
        {
            Forget(id);
            return null;
        }

        var job = PrintMapping.ToJob(dto);
        Update(job);
        return job;
    }

    public async Task<PrintJobPage> GetJobsAsync(PrintJobQuery? query = null, CancellationToken cancellationToken = default)
    {
        var request = PrintMapping.ToRequest(query ?? new PrintJobQuery());
        return PrintMapping.ToPage(await CallAsync("GET /Print/GetAll", () => print.SearchJobsAsync(request, cancellationToken)));
    }

    public async Task<PrintJob> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var job = PrintMapping.ToJob(await CallAsync("POST /Print/Cancel", () => print.CancelAsync(id, cancellationToken)));
        Update(job);
        return job;
    }

    public async Task<bool> RefreshActiveJobsAsync(CancellationToken cancellationToken = default)
    {
        List<(PrintJob Job, DateTimeOffset Since)> followed;
        lock (gate)
        {
            followed = [.. active.Values];
        }

        foreach (var (job, since) in followed)
        {
            if (time.GetUtcNow() - since > FollowFor)
            {
                logger.LogWarning("Print job {JobId} is still {Status} after {Hours} h, no longer followed", job.Id, job.Status, FollowFor.TotalHours);
                Forget(job.Id);
                continue;
            }

            PrintJob? fresh;
            try
            {
                fresh = await print.GetJobAsync(job.Id, cancellationToken) is { } dto ? PrintMapping.ToJob(dto) : null;
            }
            catch (PrintException ex)
            {
                // The print server is probably down or restarting: try again next round. Not a warning every 3 seconds.
                logger.LogDebug(ex, "Could not check print job {JobId} ({Problem})", job.Id, ex.Problem);
                break;
            }

            if (fresh is null)
            {
                Forget(job.Id);
            }
            else
            {
                Update(fresh);
            }
        }

        return HasActiveJobs;
    }

    public async Task WaitForJobsAsync(CancellationToken cancellationToken = default)
    {
        await jobAdded.WaitAsync(cancellationToken);
        while (jobAdded.Wait(0))
        {
            // One wake-up is enough, however many jobs were sent.
        }
    }

    private async Task EnsureConfiguredAsync(CancellationToken cancellationToken)
    {
        if (!await print.IsConfiguredAsync(cancellationToken))
        {
            // Print:ApiKey or Print:BaseUrl is missing (Documents/Print.md).
            throw new PrintException(HttpStatusCode.InternalServerError, PrintProblem.NotConfigured, "Printeren er ikke sat op endnu.");
        }
    }

    private async Task<int> FindOnlyPrinterAsync(CancellationToken cancellationToken)
    {
        var status = await GetStatusAsync(cancellationToken);
        return status.Printers switch
        {
            [var only] => only.Id,
            [] => throw new PrintException(HttpStatusCode.BadGateway, PrintProblem.NoPrinter, "Printserveren har ingen printer."),

            // Print:PrinterId must say which one: a missing setting, so 500.
            _ => throw new PrintException(HttpStatusCode.InternalServerError, PrintProblem.NoPrinter, "Der er flere printere. Vælg, hvilken Family Hub skal bruge."),
        };
    }

    private async Task<byte[]?> TryDownloadPhotoAsync(RecipeDto recipe, CancellationToken cancellationToken)
    {
        if (!recipe.HasImage)
        {
            return null;
        }

        try
        {
            return await recipeBook.DownloadImageAsync(recipe.ImageUrl!, cancellationToken);
        }
        catch (RecipeBookException ex)
        {
            // The recipe is what matters: print it without the photo.
            logger.LogWarning(ex, "Could not fetch the photo for recipe {RecipeId} ({Problem}), printing without it", recipe.Id, ex.Problem);
            return null;
        }
    }

    // Every call to the print server goes through here, so its failures are logged once, with the print server's own detail.
    private async Task<T> CallAsync<T>(string call, Func<Task<T>> send)
    {
        try
        {
            return await send();
        }
        catch (PrintException ex)
        {
            var level = ex.Problem is PrintProblem.Offline or PrintProblem.Unauthorized or PrintProblem.Failed ? LogLevel.Warning : LogLevel.Debug;
            logger.Log(level, ex, "Print server call {Call} failed ({Problem}, {Status}): {Detail}",
                call, ex.Problem, (int?)ex.UpstreamStatusCode, ex.UpstreamDetail);
            throw;
        }
    }

    private void Follow(PrintJob job)
    {
        if (!job.IsFinished)
        {
            lock (gate)
            {
                active[job.Id] = (job, time.GetUtcNow());
            }

            jobAdded.Release();
        }

        Notify(job);
    }

    /// <summary>Stores a newer version of a followed job and tells the screens if anything they show has changed.</summary>
    private void Update(PrintJob job)
    {
        lock (gate)
        {
            if (!active.TryGetValue(job.Id, out var current))
            {
                return;
            }

            if (job.IsFinished)
            {
                active.Remove(job.Id);
            }
            else
            {
                active[job.Id] = (job, current.Since);
            }

            if (job.IsFinished == current.Job.IsFinished && SameProgress(job, current.Job))
            {
                return;
            }
        }

        if (job.IsFinished)
        {
            logger.LogInformation("Print job {JobId} finished: {Status} {Message}", job.Id, job.Status, job.StatusMessage);
        }

        Notify(job);
    }

    private void Forget(Guid id)
    {
        lock (gate)
        {
            active.Remove(id);
        }
    }

    // UpdatedAt changes on every check by the print server, so only what a screen shows counts.
    private static bool SameProgress(PrintJob a, PrintJob b) =>
        a.Status == b.Status
        && a.Problem == b.Problem
        && a.ImpressionsCompleted == b.ImpressionsCompleted
        && a.Attempts == b.Attempts;

    private void Notify(PrintJob job)
    {
        if (JobChanged is not { } handlers)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList().Cast<Action<PrintJob>>())
        {
            try
            {
                handler(job);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "A PrintJobManager.JobChanged handler failed");
            }
        }
    }
}
