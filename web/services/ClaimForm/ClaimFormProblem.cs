namespace web.Services.ClaimForm;

/// <summary>What kind of problem a <see cref="ClaimFormException"/> is. The claim manager decides from it whether to try again.</summary>
public enum ClaimFormProblem
{
    /// <summary>ClaimForm:Url is not an http(s) address.</summary>
    NotConfigured,

    /// <summary>The browser (Playwright's Chromium or the channel in ClaimForm:BrowserChannel) or Playwright's driver is missing.</summary>
    BrowserMissing,

    /// <summary>The form could not be loaded (no network, DNS, the server did not answer).</summary>
    Unreachable,

    /// <summary>The form did not load or fill within ClaimForm:TimeoutSeconds.</summary>
    Timeout,

    /// <summary>The form is not the one the app knows: a field or a choice is missing, or the page tried to send something.</summary>
    FormChanged,

    /// <summary>The form did not accept the claim: it shows an error under a field, or an answer is not in what it would send.</summary>
    Rejected,

    /// <summary>Only when sending: the form would send something else than what was filled in before (and the family could see), so it must be filled again.</summary>
    Outdated,

    /// <summary>
    /// Only when sending: the app does not run in production, so the form was filled and checked, but neither »Næste« nor »Send« was
    /// pressed. Nothing is wrong and nothing was sent.
    /// </summary>
    TestMode,
}
