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
using web.Services.Print.Dtos;
using web.Services.Print.Interface;
using web.Services.RecipeBook;
using web.Services.RecipeBook.Interfaces;

namespace web.Managers.PrintJobs;

/// <summary>
/// Printing for every menu (see <see cref="IPrintJobManager"/>). The jobs are followed in memory only, for at most
/// <see cref="FollowFor"/>: they live on the print server. Logs what goes wrong with the print server once, with the client's own detail.
/// </summary>
/// <param name="print">
/// Creates the print client for one call. The client needs a valid address when it is created, and printing may be without one, so it
/// is only created once <see cref="PrintSetup"/> says printing is set up (Program.cs).
/// </param>
public sealed class PrintJobManager(
    Func<IPrint> print,
    IConfiguration configuration,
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

    public Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default) => Task.FromResult(PrintSetup.From(configuration).IsConfigured);

    public async Task<PrintServerStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var health = await CallAsync(PrintCall.Health, (client, token) => client.GetHealthAsync(new GetHealthRequestDto(), token), cancellationToken);
        return PrintMapping.ToStatus(health, time.GetUtcNow());
    }

    public async Task<PrintJob> PrintRecipeAsync(RecipeDto recipe, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        EnsureConfigured();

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
        EnsureConfigured();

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
        EnsureConfigured();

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
        var setup = EnsureConfigured();

        if (PrintValidation.Validate(pdf.Span, printOptions) is { } problem)
        {
            throw new PrintException(HttpStatusCode.BadRequest, PrintProblem.Invalid, problem);
        }

        var printerId = printOptions.PrinterId ?? setup.PrinterId ?? await FindOnlyPrinterAsync(cancellationToken);
        var request = PrintMapping.ToRequest(printerId, pdf.Span, printOptions);
        var job = await CallAsync(PrintCall.Submit,
            async (client, token) => PrintMapping.ToJob(await client.SubmitPrintJobsAsync(request, token)), cancellationToken);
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
        var job = await CallAsync(PrintCall.Job, (client, token) => FindJobAsync(client, id, token), cancellationToken);
        if (job is null)
        {
            Forget(id);
            return null;
        }

        Update(job);
        return job;
    }

    public async Task<PrintJobPage> GetJobsAsync(PrintJobQuery? query = null, CancellationToken cancellationToken = default)
    {
        var request = PrintMapping.ToRequest(query ?? new PrintJobQuery());
        return await CallAsync(PrintCall.Job, async (client, token) => PrintMapping.ToPage(await client.GetAllPrintJobsAsync(request, token)), cancellationToken);
    }

    public async Task<PrintJob> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // A 409 means "being sent right now" for a job Family Hub still follows, otherwise "already done".
        var request = new CancelPrintJobsRequestDto { Id = id };
        var job = await CallAsync(PrintCall.Cancel,
            async (client, token) => PrintMapping.ToJob(await client.CancelPrintJobsAsync(request, token)), cancellationToken, jobUnfinished: IsFollowed(id));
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
                fresh = await SendAsync(PrintCall.Job, (client, token) => FindJobAsync(client, job.Id, token), cancellationToken);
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

    private PrintSetup EnsureConfigured()
    {
        var setup = PrintSetup.From(configuration);
        if (!setup.IsConfigured)
        {
            // Print:ApiKey or Print:BaseUrl is missing (the manual, section 7).
            throw PrintErrors.NotConfigured();
        }

        return setup;
    }

    private async Task<Guid> FindOnlyPrinterAsync(CancellationToken cancellationToken)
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

    // Every call to the print server goes through here, so its failures are logged once. The client's own exception (endpoint and
    // status code, never the key) is the inner exception.
    private async Task<T> CallAsync<T>(PrintCall call, Func<IPrint, CancellationToken, Task<T>> send, CancellationToken cancellationToken, bool jobUnfinished = false)
    {
        try
        {
            return await SendAsync(call, send, cancellationToken, jobUnfinished);
        }
        catch (PrintException ex)
        {
            var level = ex.Problem is PrintProblem.Offline or PrintProblem.Unauthorized or PrintProblem.Failed ? LogLevel.Warning : LogLevel.Debug;
            logger.Log(level, ex, "Print server call {Call} failed ({Problem}, {Status})", call, ex.Problem, (int?)ex.UpstreamStatusCode);
            throw;
        }
    }

    /// <summary>
    /// One call with its own timeout (Print:RequestTimeoutSeconds, three times as long for a document). The client's failures become a
    /// <see cref="PrintException"/> with a Danish message (<see cref="PrintErrors"/>). Not logged: <see cref="CallAsync"/> does that.
    /// </summary>
    private async Task<T> SendAsync<T>(PrintCall call, Func<IPrint, CancellationToken, Task<T>> send, CancellationToken cancellationToken, bool jobUnfinished = false)
    {
        var setup = EnsureConfigured();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(setup.TimeoutFor(call));
        try
        {
            return await send(print(), timeout.Token);
        }
        catch (Exception ex) when (PrintErrors.Translate(ex, call, cancellationToken.IsCancellationRequested, jobUnfinished) is { } failure)
        {
            throw failure;
        }
    }

    /// <summary>The job, or null if the print server no longer has it (404).</summary>
    private static async Task<PrintJob?> FindJobAsync(IPrint client, Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return PrintMapping.ToJob(await client.GetByIdPrintJobsAsync(new GetByIdPrintJobsRequestDto { Id = id }, cancellationToken));
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    private bool IsFollowed(Guid id)
    {
        lock (gate)
        {
            return active.ContainsKey(id);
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
