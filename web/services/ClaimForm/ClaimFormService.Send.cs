using System.Net;
using System.Text.Json;
using Microsoft.Playwright;
using web.Services.ClaimForm.Dtos.Fill;
using web.Services.ClaimForm.Dtos.Send;

namespace web.Services.ClaimForm;

// Sending: the form filled as in FillAsync, »Næste« (which sends nothing: it shows the page »Bekræft oplysninger«) and »Send«, which posts the
// claim once. The gate decides what happened: until the claim has passed it, every problem is an exception and nothing was sent.
// Afterwards nothing is an exception any more, but a refusal by the form's server.
// Only in production: anywhere else the form is filled and compared as always, but neither button is pressed and the page has no way out.
public partial class ClaimFormService
{
    private const string NextButton = "button.next-btn";
    private const string SendButton = "button.submit-btn";
    private const string SuccessMessage = ".success-message";

    /// <summary>How long the form's server may take to answer the claim, before it is unconfirmed.</summary>
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(60);

    // Decided here and not on the screens, so nothing can get around it. Every other environment is a test, also one nobody has thought of.
    // A form on this computer itself is the local copy that demo runs and tests use (demo-claim-form.mjs), never Rubin Medical.
    public bool SendsForReal => SendsForRealTo(ConfiguredAddress());

    private bool SendsForRealTo(Uri? address) => environment.IsProduction() || address is { IsLoopback: true };

    public async Task<SendResponseDto> SendAsync(
        FillRequestDto request, IReadOnlyList<FilledFieldDto> approved, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(approved);
        var address = Address();
        var expected = ClaimFormFields.All(request);
        var forReal = SendsForRealTo(address);
        var gate = new ClaimFormSendGate();
        if (!forReal)
        {
            // Locked before the page opens: whatever happens on it, nothing can leave it.
            gate.Lock();
        }

        var sending = new Sending();
        try
        {
            return await InBrowserAsync(
                (browser, stage) => SendPageAsync(browser, address, request, expected, approved, forReal, gate, sending, stage),
                TimeSpan.FromSeconds(TimeoutSeconds()) + AnswerTimeout, cancellationToken);
        }
        catch (Exception) when (!gate.Lock() && !sending.Refused)
        {
            // The claim had left the page: too late to say that nothing was sent. The server's answer decides, when it came.
            return sending.ToResponse();
        }
    }

    private async Task<SendResponseDto> SendPageAsync(
        IBrowser browser, Uri address, FillRequestDto request, IReadOnlyList<ClaimFormEntry> expected, IReadOnlyList<FilledFieldDto> approved,
        bool forReal, ClaimFormSendGate gate, Sending sending, Stage stage)
    {
        await using var context = await NewContextAsync(browser);
        var form = await OpenPageAsync(context, gate);
        var page = form.Page;
        var submission = await FillFormAsync(form, address, request, expected, stage);

        // Only what was filled in before, and the claim shows, is sent.
        sending.Fields = ToFields(submission);
        if (!sending.Fields.Select(x => (x.Label, x.Value)).SequenceEqual(approved.Select(x => (x.Label, x.Value))))
        {
            throw new ClaimFormException(HttpStatusCode.Conflict, ClaimFormProblem.Outdated,
                "Oplysningerne er ændret, siden blanketten blev udfyldt. Intet er sendt.");
        }

        var target = await ReadAsync<SendTarget>(page, ClaimFormScripts.ReadTarget);
        if (!Uri.TryCreate(target?.Endpoint, UriKind.Absolute, out var endpoint) || endpoint.GetLeftPart(UriPartial.Authority) != address.GetLeftPart(UriPartial.Authority))
        {
            throw Changed("Blanketten vil sende til en anden adresse end sin egen. Intet er sendt.");
        }

        if (!forReal)
        {
            ThrowIfStopped(form);
            throw new ClaimFormException(HttpStatusCode.Conflict, ClaimFormProblem.TestMode,
                "Family Hub kører ikke i produktion. Blanketten er udfyldt og tjekket, men intet er sendt.");
        }

        sending.RequestId = target!.RequestId;

        // »Næste« sends nothing: the form shows every answer on the page »Bekræft oplysninger«, which is kept as a PDF.
        stage.Name = Stage.Confirming;
        await page.Locator(NextButton).ClickAsync();
        var send = page.Locator(SendButton);
        await send.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        var confirmed = await ReadAsync<List<SubmittedField>>(page, ClaimFormScripts.ReadSubmission);
        if (confirmed is null || !confirmed.SequenceEqual(submission))
        {
            throw Changed("Blanketten ændrede svarene efter »Næste«. Intet er sendt.");
        }

        stage.Name = Stage.Printing;
        sending.ConfirmationPdf = await PrintAsync(page, "Bekræftet");
        ThrowIfStopped(form);

        stage.Name = Stage.Sending;
        if (!gate.Open(target.Endpoint!))
        {
            throw Changed("Afsendelsen blev afbrudt. Intet er sendt.");
        }

        await PressSendAsync(send, gate);
        ReadAnswer(await gate.Answer.WaitAsync(AnswerTimeout), sending);
        if (sending.Outcome == SendOutcome.Sent)
        {
            await ReadReceiptAsync(page, address, sending);
        }

        return sending.ToResponse();
    }

    // Presses »Send« and returns when the claim has left the page. When it does not, the gate is locked, so it never will.
    private static async Task PressSendAsync(ILocator send, ClaimFormSendGate gate)
    {
        try
        {
            await send.ClickAsync();
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException && gate.HasPassed)
        {
            // Pressed, and the page has gone on.
        }

        await Task.WhenAny(gate.PassedRequest, Task.Delay(TimeSpan.FromMilliseconds(StepTimeoutMs)));
        if (gate.Lock())
        {
            throw Changed("Der skete ikke noget, da der blev trykket på »Send«. Intet er sendt.");
        }
    }

    // The claim's way out: sent once, and the page gets the server's answer, so it shows its receipt as always.
    private async Task PassAsync(IRoute route, ClaimFormSendGate gate)
    {
        ClaimFormAnswer? answer = null;
        try
        {
            answer = await PostClaimAsync(route);
        }
        catch (Exception)
        {
            // No answer (the connection broke, too slow, the browser was closed): the claim may have been received.
        }

        gate.SetAnswer(answer);
        try
        {
            await (answer is null || answer.IsRedirect
                ? route.AbortAsync()
                : route.FulfillAsync(new RouteFulfillOptions { Status = answer.Status, ContentType = answer.ContentType, Body = answer.Body }));
        }
        catch (PlaywrightException)
        {
            // The page is gone. The answer is kept.
        }
    }

    /// <summary>
    /// Sends the claim with the page's own headers and cookies, but not through the browser: a browser sends a request again by itself, when
    /// the server closes a used connection without an answer, and follows a 307 with the claim once more. This is one request over the wire.
    /// Tests answer here themselves.
    /// </summary>
    internal virtual async Task<ClaimFormAnswer> PostClaimAsync(IRoute route)
    {
        var response = await route.FetchAsync(new RouteFetchOptions
        {
            MaxRedirects = 0,
            MaxRetries = 0,
            Timeout = (float)AnswerTimeout.TotalMilliseconds,
        });
        return new ClaimFormAnswer(response.Status, response.Headers.GetValueOrDefault("content-type"), await response.TextAsync());
    }

    // 2xx: the server has the claim. 4xx: it refused it, so it was not received. Anything else, or no answer: nobody knows.
    private static void ReadAnswer(ClaimFormAnswer? answer, Sending sending)
    {
        if (answer is null)
        {
            return;
        }

        sending.ResponseBody = answer.Body;
        if (answer.Status is >= 200 and < 300)
        {
            sending.Outcome = SendOutcome.Sent;
        }
        else if (answer.Status is >= 400 and < 500)
        {
            sending.Refused = true;
            throw new ClaimFormException(HttpStatusCode.BadRequest, ClaimFormProblem.Rejected,
                $"Rubin Medical tog ikke imod reklamationen (svar {answer.Status}).");
        }
    }

    // The form's text after »Send« and the page as a PDF. The claim is sent, so nothing here may fail it.
    private static async Task ReadReceiptAsync(IPage page, Uri address, Sending sending)
    {
        try
        {
            if (ClaimFormReceipt.RedirectOf(sending.ResponseBody) is not null)
            {
                await page.WaitForURLAsync(url => url != address.ToString());
                sending.ReceiptText = ClaimFormReceipt.TextOf(await page.Locator("body").InnerTextAsync());
            }
            else
            {
                var message = page.Locator(SuccessMessage).First;
                await message.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
                sending.ReceiptText = ClaimFormReceipt.TextOf(await message.InnerTextAsync());
            }
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException)
        {
            // Another page than expected: the PDF shows it.
        }

        try
        {
            sending.ReceiptPdf = await PrintAsync(page, "Sendt");
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException)
        {
            // Sent without a receipt.
        }
    }

    private sealed record SendTarget(string? Endpoint, string? RequestId);

    /// <summary>What is known about the sending so far, so it can be told also when something fails after the claim left the page.</summary>
    private sealed class Sending
    {
        public SendOutcome Outcome { get; set; } = SendOutcome.Unconfirmed;

        /// <summary>The server refused the claim (4xx): it left the page, but was not received.</summary>
        public bool Refused { get; set; }

        public List<FilledFieldDto> Fields { get; set; } = [];
        public byte[] ConfirmationPdf { get; set; } = [];
        public byte[] ReceiptPdf { get; set; } = [];
        public string? ReceiptText { get; set; }
        public string? RequestId { get; set; }
        public string? ResponseBody { get; set; }

        public SendResponseDto ToResponse() => new()
        {
            Outcome = Outcome,
            Fields = Fields,
            ConfirmationPdf = ConfirmationPdf,
            ReceiptPdf = ReceiptPdf,
            ReceiptText = ReceiptText,
            Reference = Outcome == SendOutcome.Sent ? ClaimFormReceipt.ReferenceOf(ResponseBody) : null,
            RequestId = RequestId,
            ResponseBody = ResponseBody,
        };
    }
}
