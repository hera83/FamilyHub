namespace web.Data.Models;

/// <summary>Why the claim form could not be filled or sent (the last try). Stored as text.</summary>
public enum GlucoseClaimProblem
{
    /// <summary>The form's address (ClaimForm:Url) is not set.</summary>
    NotConfigured,

    /// <summary>The browser that fills the form is missing on the server.</summary>
    BrowserMissing,

    /// <summary>The form could not be reached.</summary>
    Unreachable,

    /// <summary>The form did not answer in time.</summary>
    Timeout,

    /// <summary>The form is not as expected (a field or a choice is missing).</summary>
    FormChanged,

    /// <summary>The form did not accept a value (the message names the field).</summary>
    Rejected,

    /// <summary>Something else went wrong.</summary>
    Unexpected,

    /// <summary>The form was filled, but the PDF of it could not be saved (step 82).</summary>
    NotSaved,

    /// <summary>The form would send something other than the family has seen, so it was not sent, but is filled again (step 85).</summary>
    Outdated,

    /// <summary>»Send« was pressed outside production: the form was filled and checked again, but nothing was sent (step 89). Nothing is wrong.</summary>
    TestMode,
}
