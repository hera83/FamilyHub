namespace web.Services.ClaimForm.Dtos.Fill;

/// <summary>One field the form would send: its label and its value as the form shows it (a choice's text, a date as yyyy-MM-dd).</summary>
public sealed class FilledFieldDto
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
