namespace web.Services.ClaimForm.Dtos.Fill;

/// <summary>
/// The form filled and checked, but not sent: the fields the form itself would send, in the form's order, and the page as a PDF.
/// </summary>
public sealed class FillResponseDto
{
    public List<FilledFieldDto> Fields { get; set; } = [];

    /// <summary>The filled form as a PDF (A4), made by the browser when the form had accepted every value. Holds personal data.</summary>
    public byte[] Pdf { get; set; } = [];
}
