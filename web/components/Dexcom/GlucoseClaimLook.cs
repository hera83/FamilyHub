using web.Components.Ui;
using web.Data.Models;
using web.Extensions;
using web.Managers.GlucoseDevices.Rules;
using web.Managers.GlucoseClaims.Dtos;
using web.Managers.GlucoseClaims.Rules;
using web.Repositories.GlucoseClaimFiles.Dtos;
using web.Repositories.GlucoseClaims.Dtos;

namespace web.Components.Dexcom;

/// <summary>How a claim is shown on Dexcom-indstillinger and in its dialogs. Pure functions – unit-tested.</summary>
public static class GlucoseClaimLook
{
    /// <summary>The day in the household's time zone.</summary>
    public static DateOnly LocalDay(DateTimeOffset time, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, timeZone).DateTime);

    /// <summary>"12. okt. 2027": a date on a box, which is often next year.</summary>
    public static string BoxDate(DateOnly date) => date.ToString("d. MMM yyyy", DanishFormatHelper.Culture);

    /// <summary>The claim's line in the list: "Fejlede 12. dec. · Sensorens klister løsnede sig fra huden før tid".</summary>
    public static string Title(GlucoseClaimDto claim) =>
        string.Join(" · ", new[]
        {
            claim.Details.FailedOn is { } failed ? $"Fejlede {DanishFormatHelper.DayMonth(failed)}" : null,
            claim.Details.Issue?.Label,
        }.OfType<string>());

    /// <summary>
    /// The line under the claim in the list: the sensor and, if Rubin Medical answered with one, the claim's id there: "LOT 1234567 · … · Id
    /// RM-4711". It only breaks between the parts, never inside a date.
    /// </summary>
    public static string Subtitle(GlucoseClaimDto claim)
    {
        var text = claim.State.ReceiptReference is { } id ? $"{SensorText(claim.Details)} · Id {id}" : SensorText(claim.Details);
        return string.Join(" · ", text.Split(" · ").Select(part => part.Replace(' ', '\u00A0')));
    }

    /// <summary>The sensor the claim is over: "LOT 1234567 · Holdbarhed 1. mar. 2027 · Sat i 2. dec.".</summary>
    public static string SensorText(GlucoseClaimDetailsDto details) =>
        string.Join(" · ", new[]
        {
            details.Lot is { } lot ? $"LOT {lot}" : null,
            details.ExpiresOn is { } expires ? $"Holdbarhed {BoxDate(expires)}" : null,
            details.InsertedOn is { } inserted ? $"Sat i {DanishFormatHelper.DayMonth(inserted)}" : null,
        }.OfType<string>());

    /// <summary>The status badge's colour: sent is green, a failure red, what somebody has to look at yellow, work going on or ready to send blue, the queue neutral.</summary>
    public static HubTone Tone(SensorClaimProgress progress) => progress switch
    {
        SensorClaimProgress.Sent => HubTone.Success,
        SensorClaimProgress.Failed or SensorClaimProgress.NotSent => HubTone.Danger,
        SensorClaimProgress.WaitingForDetails or SensorClaimProgress.Retrying or SensorClaimProgress.SendUnconfirmed => HubTone.Warning,
        SensorClaimProgress.Filling or SensorClaimProgress.Filled or SensorClaimProgress.Tested or SensorClaimProgress.SendQueued or SensorClaimProgress.Sending => HubTone.Info,
        _ => HubTone.Neutral,
    };

    /// <summary>The status badge's icon, so the colour never stands alone.</summary>
    public static IconName Icon(SensorClaimProgress progress) => progress switch
    {
        SensorClaimProgress.Sent => IconName.CheckCircle,
        SensorClaimProgress.Filled or SensorClaimProgress.Tested => IconName.FileText,
        SensorClaimProgress.Failed or SensorClaimProgress.NotSent => IconName.XCircle,
        SensorClaimProgress.WaitingForDetails or SensorClaimProgress.SendUnconfirmed => IconName.AlertTriangle,
        SensorClaimProgress.Retrying => IconName.Refresh,
        SensorClaimProgress.SendQueued or SensorClaimProgress.Sending => IconName.Send,
        _ => IconName.Clock,
    };

    /// <summary>"Prøv igen" is offered for a claim that failed or waits for a retry.</summary>
    public static bool CanRetry(SensorClaimProgress progress) => progress is SensorClaimProgress.Failed or SensorClaimProgress.Retrying;

    /// <summary>"Send" is offered for a filled claim, also one that was not sent the last time or only tested.</summary>
    public static bool CanSend(SensorClaimProgress progress) =>
        progress is SensorClaimProgress.Filled or SensorClaimProgress.NotSent or SensorClaimProgress.Tested;

    /// <summary>
    /// "Registrér ny sensor" is offered when the claim will not go on to "Skiftet" by itself: it is sent, or something is in the way. Not while
    /// the form is filled or sent, and not when it waits for "Send".
    /// </summary>
    public static bool OffersNewSensor(SensorClaimProgress progress) =>
        progress is not (SensorClaimProgress.Queued or SensorClaimProgress.Filling or SensorClaimProgress.Filled
            or SensorClaimProgress.SendQueued or SensorClaimProgress.Sending);

    /// <summary>The heading over the form's fields: what will be sent, or what was.</summary>
    public static string FieldsHeading(SensorClaimProgress progress) => progress switch
    {
        SensorClaimProgress.Sent => "Det, der blev sendt",
        SensorClaimProgress.SendUnconfirmed => "Det, der måske blev sendt",
        _ => "Det, der bliver sendt",
    };

    /// <summary>Whether the form is sent, in one sentence under the title of a file: the PDF alone does not say it.</summary>
    public static string SentText(GlucoseClaimStatus status) => status switch
    {
        GlucoseClaimStatus.Sent => "Reklamationen er sendt.",
        GlucoseClaimStatus.SendUnconfirmed => "Det er ikke sikkert, at Rubin Medical har fået reklamationen.",
        GlucoseClaimStatus.SendQueued or GlucoseClaimStatus.Sending => "Reklamationen er på vej.",
        _ => "Reklamationen er ikke sendt.",
    };

    /// <summary>A file's name on the screen: "Udfyldt blanket". The name it is opened with (and its date) comes from the server.</summary>
    public static string FileTitle(GlucoseClaimFileDto file) => ClaimFileRules.Title(file.Kind);

    /// <summary>The line under a file: "PDF · 132 kB · gemt i dag kl. 14:05".</summary>
    public static string FileSubtitle(GlucoseClaimFileDto file, DateTimeOffset now, TimeZoneInfo timeZone) =>
        $"{FileType(file)} · {FileSize(file.SizeBytes)} · gemt {GlucoseDeviceRules.When(file.CreatedAt, now, timeZone)}";

    /// <summary>"PDF" for a PDF, otherwise the file name's extension in capitals.</summary>
    public static string FileType(GlucoseClaimFileDto file) =>
        file.ContentType == ClaimFileRules.PdfContentType
            ? "PDF"
            : Path.GetExtension(file.OriginalFileName).TrimStart('.').ToUpperInvariant() is { Length: > 0 } extension ? extension : "Fil";

    /// <summary>"820 B", "132 kB" or "1,2 MB" (1 kB = 1024 bytes, as the operating system shows it).</summary>
    public static string FileSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{Math.Max(1, (int)Math.Round(bytes / 1024d, MidpointRounding.AwayFromZero))} kB",
        _ => (bytes / (1024d * 1024d)).ToString("0.#", DanishFormatHelper.Culture) + " MB",
    };

    /// <summary>The address that shows a file (<c>ClaimFilesController.Show</c>).</summary>
    public static string FileUrl(Guid id) => $"/ClaimFiles/Show/{id:D}";

    /// <summary>
    /// The address in the dialog's frame: the browser's own PDF view without its toolbar and side panel, the page as wide as the frame.
    /// So there are no buttons to print or download on the kitchen screen.
    /// </summary>
    public static string FileViewUrl(Guid id) => FileUrl(id) + "#toolbar=0&navpanes=0&view=FitH";
}
