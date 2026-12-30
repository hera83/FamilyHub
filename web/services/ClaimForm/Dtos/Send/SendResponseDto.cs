using web.Services.ClaimForm.Dtos.Fill;

namespace web.Services.ClaimForm.Dtos.Send;

/// <summary>
/// A claim that left the browser: whether the form's server took it, what was sent, the page after »Næste« and the receipt after »Send«.
/// Everything but <see cref="Outcome"/> and <see cref="Fields"/> is what could be read; a missing receipt never means that it was not sent.
/// Holds personal data.
/// </summary>
public sealed class SendResponseDto
{
    public SendOutcome Outcome { get; set; }

    /// <summary>The fields that were sent, in the form's order.</summary>
    public List<FilledFieldDto> Fields { get; set; } = [];

    /// <summary>The page »Bekræft oplysninger« after »Næste« as a PDF: every answer as it was sent, made right before »Send«.</summary>
    public byte[] ConfirmationPdf { get; set; } = [];

    /// <summary>The form's page after »Send« as a PDF. Empty when it could not be made, or without a receipt.</summary>
    public byte[] ReceiptPdf { get; set; } = [];

    /// <summary>The form's own text after »Send« (»Tak for din henvendelse …«), or null.</summary>
    public string? ReceiptText { get; set; }

    /// <summary>The id or number in the server's answer, or null when it has none.</summary>
    public string? Reference { get; set; }

    /// <summary>The form's own id for this filling (xLimeFormsRequestId), sent with the claim, or null.</summary>
    public string? RequestId { get; set; }

    /// <summary>The server's answer as it came, or null.</summary>
    public string? ResponseBody { get; set; }
}
