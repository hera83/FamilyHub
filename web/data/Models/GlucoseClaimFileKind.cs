namespace web.Data.Models;

/// <summary>What a claim's file is. Stored as text.</summary>
public enum GlucoseClaimFileKind
{
    /// <summary>The claim form as it was filled in, as a PDF (the browser prints it right after filling, step 81). One per claim.</summary>
    FilledForm,
}
