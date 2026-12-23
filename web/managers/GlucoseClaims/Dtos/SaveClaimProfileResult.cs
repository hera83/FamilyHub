namespace web.Managers.GlucoseClaims.Dtos;

/// <summary>The outcome of saving a member's details for a claim.</summary>
public enum SaveClaimProfileResult
{
    /// <summary>Saved, or deleted when every field was empty.</summary>
    Saved,

    /// <summary>A field that is filled in is not valid (<c>ClaimProfileRules.Error</c>): the e-mail, the phone or the postal code. Nothing is saved.</summary>
    Invalid,
}
