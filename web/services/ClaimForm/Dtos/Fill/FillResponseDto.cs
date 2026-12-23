namespace web.Services.ClaimForm.Dtos.Fill;

/// <summary>The form filled and checked, but not sent: the fields the form itself would send, in the form's order.</summary>
public sealed class FillResponseDto
{
    public List<FilledFieldDto> Fields { get; set; } = [];
}
