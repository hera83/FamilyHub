using System.Net;
using System.Text.Json;
using Microsoft.Playwright;
using web.Services.ClaimForm.Dtos.Fill;
using web.Services.ClaimForm.Interfaces;

namespace web.Services.ClaimForm;

/// <summary>
/// Light pattern without HTTP: Rubin Medical's claim form (Lime Forms) is a Vue app with conditional fields and its own
/// validation, so it is filled in a browser without a screen (Microsoft.Playwright). <c>ClaimForm:*</c> is read on every call.
/// <c>FillAsync</c> never sends: it presses no button and no Enter, every request that is not GET/HEAD/OPTIONS is stopped, and dialogs are
/// dismissed. When the form has accepted every value, the browser saves the page as a PDF (made by the browser itself, it sends nothing).
/// <c>SendAsync</c> (ClaimFormService.Send.cs) fills the form the same way, goes on with »Næste« and presses »Send« once – only in
/// production (<see cref="SendsForReal"/>). Anywhere else it stops before »Næste«.
/// A singleton; every call has its own browser. Logs nothing: the fields are personal data.
/// </summary>
public partial class ClaimFormService(IConfiguration configuration, IHostEnvironment environment) : IClaimFormService
{
    public const int DefaultTimeoutSeconds = 90;

    /// <summary>How long one step on the page (a field, a choice) may take, before the form is taken as changed.</summary>
    private const float StepTimeoutMs = 15_000;

    /// <summary>How many times the issue is chosen again, when the form has hidden an answer (see <see cref="FillAnswersAsync"/>).</summary>
    private const int MaxReselects = 3;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>The width of the PDF's page without the margins, in CSS pixels: A4 (210 mm) less 2 x 10 mm.</summary>
    private const int PdfPageWidthPx = 718;

    /// <summary>The line at the bottom of every page of a PDF: what the page is, when (the browser's date in Danish time) and the page.</summary>
    private static string FooterTemplate(string what) =>
        "<div style=\"width:100%;padding:0 10mm;font-family:Arial,sans-serif;font-size:8px;color:#555;text-align:center;\">" +
        what + " <span class=\"date\"></span> · Side <span class=\"pageNumber\"></span> af <span class=\"totalPages\"></span></div>";

    public async Task<FillResponseDto> FillAsync(FillRequestDto request, CancellationToken cancellationToken = default)
    {
        var address = Address();
        // Every value is checked before the browser starts, so a missing answer never opens the form.
        var expected = ClaimFormFields.All(request);
        return await InBrowserAsync(
            (browser, stage) => FillPageAsync(browser, address, request, expected, stage), TimeSpan.FromSeconds(TimeoutSeconds()), cancellationToken);
    }

    // One browser for one call: started, given to the work and closed again, whatever happens. Problems become ClaimFormException.
    private async Task<T> InBrowserAsync<T>(Func<IBrowser, Stage, Task<T>> action, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var stage = new Stage();
        IPlaywright? playwright = null;
        IBrowser? browser = null;
        Task<T>? work = null;
        try
        {
            work = RunAsync(async () =>
            {
                playwright = await Playwright.CreateAsync();
                browser = await LaunchAsync(playwright);
                stage.Name = Stage.Loading;
                return await action(browser, stage);
            }, stage);
            return await work.WaitAsync(timeout, cancellationToken);
        }
        catch (TimeoutException ex) when (!cancellationToken.IsCancellationRequested && work is { IsCompleted: false })
        {
            throw new ClaimFormException(HttpStatusCode.GatewayTimeout, ClaimFormProblem.Timeout,
                $"Reklamationsblanketten blev ikke udfyldt inden for {timeout.TotalSeconds:0} sekunder. Tiden styres af ClaimForm:TimeoutSeconds.", ex);
        }
        finally
        {
            if (work is null || work.IsCompleted)
            {
                await CloseAsync(browser, playwright);
            }
            else
            {
                // A fill that did not finish in time: closing the browser stops it now, and when it has stopped, everything is closed,
                // also a browser that was still starting.
                await CloseAsync(browser, null);
                _ = work.ContinueWith(task =>
                {
                    _ = task.Exception;
                    return CloseAsync(browser, playwright);
                }, TaskScheduler.Default).Unwrap();
            }
        }
    }

    private static async Task CloseAsync(IBrowser? browser, IPlaywright? playwright)
    {
        try
        {
            if (browser is not null)
            {
                await browser.DisposeAsync();
            }
        }
        catch (PlaywrightException)
        {
            // Already closed.
        }

        playwright?.Dispose();
    }

    /// <summary>For tests: the browser context before the page opens, e.g. to answer from a recording of the form.</summary>
    protected virtual Task PrepareAsync(IBrowserContext context) => Task.CompletedTask;

    private async Task<IBrowser> LaunchAsync(IPlaywright playwright)
    {
        var channel = configuration["ClaimForm:BrowserChannel"];
        return await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Channel = string.IsNullOrWhiteSpace(channel) ? null : channel.Trim()
        });
    }

    private async Task<FillResponseDto> FillPageAsync(IBrowser browser, Uri address, FillRequestDto request, IReadOnlyList<ClaimFormEntry> expected, Stage stage)
    {
        await using var context = await NewContextAsync(browser);
        var form = await OpenPageAsync(context, gate: null);
        var submission = await FillFormAsync(form, address, request, expected, stage);

        // Only a form that accepted everything is saved as a PDF: the page as it is now, which is what the form would send.
        stage.Name = Stage.Printing;
        var pdf = await PrintAsync(form.Page, "Udfyldt");
        ThrowIfStopped(form);

        return new FillResponseDto { Fields = ToFields(submission), Pdf = pdf };
    }

    private static Task<IBrowserContext> NewContextAsync(IBrowser browser) => browser.NewContextAsync(new BrowserNewContextOptions
    {
        Locale = "da-DK",
        TimezoneId = "Europe/Copenhagen",
        ViewportSize = new ViewportSize { Width = 1280, Height = 1000 }
    });

    // The page with the form's way out closed: everything that is not a GET (or HEAD/OPTIONS) is stopped, but the one request the gate lets through.
    private async Task<FormPage> OpenPageAsync(IBrowserContext context, ClaimFormSendGate? gate)
    {
        await PrepareAsync(context);
        var form = new FormPage();

        // Registered last, so it runs first: a request is stopped before anything else sees it.
        await context.RouteAsync("**/*", async route =>
        {
            if (route.Request.Method is "GET" or "HEAD" or "OPTIONS")
            {
                await route.FallbackAsync();
                return;
            }

            if (gate?.TryPass(route.Request) == true)
            {
                await PassAsync(route, gate);
                return;
            }

            form.CountStopped();
            await route.AbortAsync();
        });

        form.Page = await context.NewPageAsync();
        form.Page.Dialog += (_, dialog) =>
        {
            form.CountStopped();
            _ = dialog.DismissAsync();
        };
        form.Page.SetDefaultTimeout(StepTimeoutMs);
        form.Page.SetDefaultNavigationTimeout(StepTimeoutMs * 2);
        return form;
    }

    // Loads the form, fills it and returns what it would send, when it has accepted every value. Presses no button.
    private static async Task<List<SubmittedField>> FillFormAsync(
        FormPage form, Uri address, FillRequestDto request, IReadOnlyList<ClaimFormEntry> expected, Stage stage)
    {
        var page = form.Page;
        stage.Name = Stage.Loading;
        await page.GotoAsync(address.ToString(), new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        await page.Locator(Field(ClaimFormFields.Product)).First.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });

        stage.Name = Stage.Checking;
        await CheckFormAsync(page);

        stage.Name = Stage.Filling;
        foreach (var entry in ClaimFormFields.PumpUser(request))
        {
            await SetAsync(page, entry, stage);
        }

        await SetAsync(page, new ClaimFormEntry(ClaimFormFieldKind.Select, ClaimFormFields.Product, ClaimFormFields.ProductG7, "Produkt"), stage);
        foreach (var entry in ClaimFormFields.Sensor(request))
        {
            await SetAsync(page, entry, stage);
        }

        await FillAnswersAsync(page, request, stage);
        await SetAsync(page, ClaimFormFields.CorrectInformationEntry(), stage);

        stage.Name = Stage.Reading;
        var errors = await ReadAsync<List<ShownError>>(page, ClaimFormScripts.Validate) ?? [];
        var submission = await ReadAsync<List<SubmittedField>>(page, ClaimFormScripts.ReadSubmission)
            ?? throw Changed("Blankettens indhold kunne ikke læses.");

        ThrowIfStopped(form);
        if (errors.Count > 0)
        {
            throw new ClaimFormException(HttpStatusCode.BadRequest, ClaimFormProblem.Rejected,
                "Blanketten godtog ikke: " + string.Join(" ", errors.Select(x => $"{Label(x.Uuid, x.Label)}: {x.Message}")));
        }

        var missing = expected
            .Where(entry => !submission.Any(field => field.Uuid == entry.Uuid && field.Value == entry.Value))
            .Select(entry => entry.Label)
            .Distinct()
            .ToList();
        if (missing.Count > 0)
        {
            throw new ClaimFormException(HttpStatusCode.BadRequest, ClaimFormProblem.Rejected,
                "Blanketten ville ikke sende: " + string.Join(", ", missing) + ".");
        }

        return submission;
    }

    private static List<FilledFieldDto> ToFields(IEnumerable<SubmittedField> submission) =>
        submission
            .Where(field => !string.IsNullOrEmpty(field.Value))
            .Select(field => new FilledFieldDto { Label = Label(field.Uuid, field.Label), Value = field.Text ?? field.Value })
            .ToList();

    private static void ThrowIfStopped(FormPage form)
    {
        if (form.Stopped > 0)
        {
            throw Changed("Blanketten prøvede at sende noget eller viste en dialog, mens den blev udfyldt. Den er stoppet, og intet er sendt.");
        }
    }

    // The browser's own PDF of the page, as it looks on the screen (A4, with the backgrounds), with every answer shown whole.
    // Makes no request to the form.
    private static async Task<byte[]> PrintAsync(IPage page, string what)
    {
        // As wide as the PDF's page (A4 without the margins), so the form has one column as in the PDF before the fields are fitted.
        await page.SetViewportSizeAsync(PdfPageWidthPx, 1000);
        await page.EvaluateAsync(ClaimFormScripts.FitForPdf);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Screen });
        return await page.PdfAsync(new PagePdfOptions
        {
            Format = "A4",
            PrintBackground = true,
            DisplayHeaderFooter = true,
            HeaderTemplate = "<span></span>",
            FooterTemplate = FooterTemplate(what),
            Margin = new Margin { Top = "12mm", Bottom = "16mm", Left = "10mm", Right = "10mm" }
        });
    }

    // Every field and every choice the service needs must be on the form; otherwise it has been changed.
    private static async Task CheckFormAsync(IPage page)
    {
        var fields = await ReadAsync<List<FormField>>(page, ClaimFormScripts.ReadForm)
            ?? throw Changed("Blankettens felter kunne ikke læses.");
        var byUuid = fields.Where(x => x.Uuid is not null).GroupBy(x => x.Uuid!).ToDictionary(x => x.Key, x => x.First());

        var missingFields = ClaimFormFields.AllFields.Where(x => !byUuid.ContainsKey(x.Uuid)).Select(x => x.Label).ToList();
        if (missingFields.Count > 0)
        {
            throw Changed("Blanketten mangler feltet " + string.Join(", ", missingFields.Select(x => $"»{x}«")) + ".");
        }

        var missingChoices = ClaimFormFields.RequiredChoices
            .Where(x => !byUuid[x.Uuid].Options.Contains(x.Value))
            .Select(x => $"»{x.Value}« i »{ClaimFormFields.LabelOf(x.Uuid)}«")
            .ToList();
        if (missingChoices.Count > 0)
        {
            throw Changed("Blanketten mangler valget " + string.Join(", ", missingChoices) + ".");
        }
    }

    /// <summary>
    /// Chooses the issue and answers its questions. The form hides an answer again when a later one changes it (»Sensoren stoppede
    /// med at vise værdier«: typing how long values were missing hides the pump's error message, and a hidden field is not sent).
    /// Choosing another issue and then the issue again shows all its questions again, and the hidden answers are written again.
    /// </summary>
    private static async Task FillAnswersAsync(IPage page, FillRequestDto request, Stage stage)
    {
        var issue = ClaimFormFields.IssueEntry(request);
        var answers = ClaimFormFields.Answers(request);
        await SetAsync(page, issue, stage);
        foreach (var answer in answers)
        {
            await SetAsync(page, answer, stage);
        }

        for (var attempt = 0; attempt < MaxReselects; attempt++)
        {
            List<ClaimFormEntry> hidden = [];
            foreach (var answer in answers)
            {
                if (!await page.Locator(Field(answer.Uuid)).First.IsVisibleAsync())
                {
                    hidden.Add(answer);
                }
            }

            if (hidden.Count == 0)
            {
                return;
            }

            var other = request.Issue == SensorIssue.StuckInApplicator ? SensorIssue.CouldNotPair : SensorIssue.StuckInApplicator;
            await SetAsync(page, issue with { Value = ClaimFormFields.IssueValue(other) }, stage);
            await SetAsync(page, issue, stage);
            foreach (var answer in hidden)
            {
                await SetAsync(page, answer, stage);
            }
        }
    }

    private static async Task SetAsync(IPage page, ClaimFormEntry entry, Stage stage)
    {
        stage.Field = entry.Label;
        switch (entry.Kind)
        {
            case ClaimFormFieldKind.Radio:
                var radio = page.Locator($"input[data-uuid=\"{entry.Uuid}\"][value=\"{Escape(entry.Value)}\"]");
                await radio.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
                await radio.CheckAsync(new LocatorCheckOptions { Force = true });
                break;
            case ClaimFormFieldKind.Select:
                var select = page.Locator($"select[data-uuid=\"{entry.Uuid}\"]");
                await select.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
                await select.SelectOptionAsync(entry.Value);
                break;
            case ClaimFormFieldKind.Text:
                var text = page.Locator($"input[data-uuid=\"{entry.Uuid}\"], textarea[data-uuid=\"{entry.Uuid}\"]").First;
                await text.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
                // FillAsync types no Enter: the form is never submitted from a text field.
                await text.FillAsync(entry.Value);
                await text.EvaluateAsync(ClaimFormScripts.Blur);
                break;
            case ClaimFormFieldKind.Date:
                await page.Locator(Field(entry.Uuid)).First.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
                if (!await page.EvaluateAsync<bool>(ClaimFormScripts.SetDate, new[] { entry.Uuid, entry.Value }))
                {
                    throw Changed($"Datofeltet »{entry.Label}« kunne ikke udfyldes.");
                }

                break;
        }
    }

    // Playwright's errors become ClaimFormException in one place (services.md rule 15). Unknown exceptions are not translated.
    private static async Task<T> RunAsync<T>(Func<Task<T>> action, Stage stage)
    {
        try
        {
            return await action();
        }
        catch (ClaimFormException)
        {
            throw;
        }
        catch (Exception ex) when (stage.Name == Stage.Printing && ex is PlaywrightException or TimeoutException)
        {
            throw new ClaimFormException(HttpStatusCode.BadGateway, ClaimFormProblem.Unreachable,
                "Browseren kunne ikke gemme blanketten som PDF. Prøv igen senere.", ex);
        }
        catch (PlaywrightException ex) when (stage.Name == Stage.Launching || IsBrowserMissing(ex))
        {
            throw new ClaimFormException(HttpStatusCode.InternalServerError, ClaimFormProblem.BrowserMissing,
                "Browseren til reklamationsblanketten mangler. Den installeres med Playwright (se manualen), eller ClaimForm:BrowserChannel peger på en browser, der ikke findes.", ex);
        }
        catch (TimeoutException ex) when (stage.Name == Stage.Loading)
        {
            throw new ClaimFormException(HttpStatusCode.GatewayTimeout, ClaimFormProblem.Timeout,
                "Reklamationsblanketten blev ikke hentet i tide. Prøv igen senere.", ex);
        }
        catch (TimeoutException ex) when (stage.Name == Stage.Confirming)
        {
            throw Changed("Blanketten viste ikke siden »Bekræft oplysninger« efter »Næste«. Intet er sendt.", ex);
        }
        catch (TimeoutException ex) when (stage.Name == Stage.Sending)
        {
            throw Changed("Der kunne ikke trykkes på »Send« i blanketten. Intet er sendt.", ex);
        }
        catch (TimeoutException ex)
        {
            throw Changed($"Blanketten viste ikke feltet »{stage.Field}« som forventet.", ex);
        }
        catch (PlaywrightException ex) when (stage.Name == Stage.Loading || ex.Message.Contains("net::ERR_", StringComparison.Ordinal))
        {
            throw new ClaimFormException(HttpStatusCode.BadGateway, ClaimFormProblem.Unreachable,
                "Reklamationsblanketten kunne ikke hentes (ClaimForm:Url). Prøv igen senere.", ex);
        }
        catch (PlaywrightException ex)
        {
            throw new ClaimFormException(HttpStatusCode.BadGateway, ClaimFormProblem.Unreachable,
                "Browseren stoppede, mens reklamationsblanketten blev udfyldt. Prøv igen senere.", ex);
        }
    }

    // Playwright's own words for a browser or a driver that is not installed (also an unknown ClaimForm:BrowserChannel).
    private static bool IsBrowserMissing(PlaywrightException ex) =>
        ex.Message.Contains("doesn't exist", StringComparison.OrdinalIgnoreCase)
        || ex.Message.Contains("Driver not found", StringComparison.OrdinalIgnoreCase)
        || ex.Message.Contains("Unsupported chromium channel", StringComparison.OrdinalIgnoreCase)
        || ex.Message.Contains("Chromium distribution", StringComparison.OrdinalIgnoreCase);

    private static async Task<T?> ReadAsync<T>(IPage page, string script) where T : class
    {
        var json = await page.EvaluateAsync<string?>(script);
        return json is null ? null : JsonSerializer.Deserialize<T>(json, JsonOptions);
    }

    private Uri Address()
    {
        if (ConfiguredAddress() is not { } address)
        {
            throw new ClaimFormException(HttpStatusCode.InternalServerError, ClaimFormProblem.NotConfigured,
                "ClaimForm:Url er ikke sat til reklamationsblankettens adresse.");
        }

        return address;
    }

    private Uri? ConfiguredAddress() =>
        Uri.TryCreate(configuration["ClaimForm:Url"]?.Trim(), UriKind.Absolute, out var address) && address.Scheme is "http" or "https" ? address : null;

    private int TimeoutSeconds() =>
        int.TryParse(configuration["ClaimForm:TimeoutSeconds"], out var seconds) && seconds > 0 ? seconds : DefaultTimeoutSeconds;

    private static string Field(string uuid) => $"[data-uuid=\"{uuid}\"]";

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    // The form's label, or the service's own name for the field when the form hides its label (the two confirmations).
    private static string Label(string uuid, string? formLabel)
    {
        var own = ClaimFormFields.LabelOf(uuid);
        return own != uuid ? own : string.IsNullOrWhiteSpace(formLabel) ? uuid : formLabel;
    }

    private static ClaimFormException Changed(string message, Exception? innerException = null) =>
        new(HttpStatusCode.BadGateway, ClaimFormProblem.FormChanged, message, innerException);

    /// <summary>Where the fill is, so a timeout can be told apart from a changed form.</summary>
    private sealed class Stage
    {
        public const string Launching = "launching";
        public const string Loading = "loading";
        public const string Checking = "checking";
        public const string Filling = "filling";
        public const string Reading = "reading";
        public const string Printing = "printing";
        public const string Confirming = "confirming";
        public const string Sending = "sending";

        public string Name { get; set; } = Launching;
        public string Field { get; set; } = string.Empty;
    }

    /// <summary>The form's page and how many times it tried to send something, or showed a dialog, when it must not.</summary>
    private sealed class FormPage
    {
        private int stopped;

        public IPage Page { get; set; } = null!;

        public int Stopped => Volatile.Read(ref stopped);

        public void CountStopped() => Interlocked.Increment(ref stopped);
    }

    private sealed record FormField(string? Uuid, string? Type, List<string> Options);

    private sealed record SubmittedField(string Uuid, string Label, string Value, string? Text);

    private sealed record ShownError(string Uuid, string Label, string Message);
}
