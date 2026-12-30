using web.Data.Models;
using web.Repositories.GlucoseClaimFiles.Dtos;
using web.Repositories.GlucoseClaims.Dtos;

namespace web.Managers.GlucoseClaims.Rules;

/// <summary>The rules for a claim's files (step 82 and 86): the PDFs of the filled form, the confirmed answers and the receipt, their names, and how long a removed claim keeps them.</summary>
public static class ClaimFileRules
{
    public const string PdfContentType = "application/pdf";

    /// <summary>
    /// How long a removed claim's files stay, so "Fortryd" gets them back with it. <c>CleanUpAsync</c> deletes them afterwards, and a
    /// restart deletes them at once (the claim is gone then).
    /// </summary>
    public static readonly TimeSpan KeptAfterRemoval = TimeSpan.FromMinutes(10);

    /// <summary>What the file is, as the family sees it: "Udfyldt blanket", "Bekræftede oplysninger" (after »Næste«) or "Kvittering" (after »Send«).</summary>
    public static string Title(GlucoseClaimFileKind kind) => kind switch
    {
        GlucoseClaimFileKind.ConfirmedForm => "Bekræftede oplysninger",
        GlucoseClaimFileKind.Receipt => "Kvittering",
        _ => "Udfyldt blanket",
    };

    /// <summary>The name the file is opened with: "Udfyldt blanket 2026-12-23.pdf" (the day it was made in the household's time).</summary>
    public static string FileName(GlucoseClaimFileKind kind, DateTimeOffset madeAt, TimeZoneInfo zone) =>
        $"{Title(kind)} {TimeZoneInfo.ConvertTime(madeAt, zone):yyyy-MM-dd}.pdf";

    /// <summary>
    /// The claim was filled, but has no PDF of the form: it was filled before step 82, or the PDF was lost. "Udfyld igen" fills it again
    /// (<c>RetryAsync</c>) and sends nothing. Without the PDF a claim cannot be sent.
    /// </summary>
    public static bool IsMissingFilledForm(GlucoseClaimDto claim, IEnumerable<GlucoseClaimFileDto> files) =>
        claim.State.Status == GlucoseClaimStatus.Filled &&
        !files.Any(x => x.ClaimId == claim.Id && x.Kind == GlucoseClaimFileKind.FilledForm);
}
