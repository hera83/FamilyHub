namespace web.Data.Models;

/// <summary>What a claim's file is, in the order they are made (the screen's order). Stored as text.</summary>
public enum GlucoseClaimFileKind
{
    /// <summary>The claim form as it was filled in, as a PDF (the browser prints it right after filling, step 81). One per claim.</summary>
    FilledForm,

    /// <summary>The form's page »Bekræft oplysninger« after »Næste«, as a PDF, made right before »Send« (step 86). One per claim.</summary>
    ConfirmedForm,

    /// <summary>The form's page after »Send«, as a PDF (step 86). One per claim.</summary>
    Receipt,
}
