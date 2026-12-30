namespace web.Services.ClaimForm;

/// <summary>What the form's server answered when the claim was sent.</summary>
internal sealed record ClaimFormAnswer(int Status, string? ContentType, string Body)
{
    /// <summary>An answer that points to another address (3xx). It is not followed: the claim could be sent once more.</summary>
    public bool IsRedirect => Status is >= 300 and < 400;
}
