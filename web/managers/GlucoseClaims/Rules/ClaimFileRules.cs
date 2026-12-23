using web.Data.Models;
using web.Repositories.GlucoseClaimFiles.Dtos;
using web.Repositories.GlucoseClaims.Dtos;

namespace web.Managers.GlucoseClaims.Rules;

/// <summary>The rules for a claim's files (step 82): the filled form as a PDF, its name, and how long a removed claim keeps its files.</summary>
public static class ClaimFileRules
{
    public const string PdfContentType = "application/pdf";

    /// <summary>
    /// How long a removed claim's files stay, so "Fortryd" gets them back with it. <c>CleanUpAsync</c> deletes them afterwards, and a
    /// restart deletes them at once (the claim is gone then).
    /// </summary>
    public static readonly TimeSpan KeptAfterRemoval = TimeSpan.FromMinutes(10);

    /// <summary>The name the filled form is opened with: "Udfyldt blanket 2026-12-23.pdf" (the day it was filled in the household's time).</summary>
    public static string FilledFormName(DateTimeOffset filledAt, TimeZoneInfo zone) =>
        $"Udfyldt blanket {TimeZoneInfo.ConvertTime(filledAt, zone):yyyy-MM-dd}.pdf";

    /// <summary>
    /// The claim was filled, but has no PDF of the form: it was filled before step 82, or the PDF was lost. "Udfyld igen" fills it again
    /// (<c>RetryAsync</c>), and the form is still never sent.
    /// </summary>
    public static bool IsMissingFilledForm(GlucoseClaimDto claim, IEnumerable<GlucoseClaimFileDto> files) =>
        claim.State.Status == GlucoseClaimStatus.Filled &&
        !files.Any(x => x.ClaimId == claim.Id && x.Kind == GlucoseClaimFileKind.FilledForm);
}
