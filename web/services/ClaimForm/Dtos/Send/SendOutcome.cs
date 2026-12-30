namespace web.Services.ClaimForm.Dtos.Send;

/// <summary>What happened after »Send« was pressed. When nothing was sent, <c>SendAsync</c> throws instead.</summary>
public enum SendOutcome
{
    /// <summary>The form's server took the claim (it answered 2xx).</summary>
    Sent,

    /// <summary>
    /// The claim left the browser, but the answer never came or was a server error. It may have been received, so it must never be
    /// sent again without the family saying so.
    /// </summary>
    Unconfirmed,
}
