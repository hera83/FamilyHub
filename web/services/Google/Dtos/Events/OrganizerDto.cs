namespace web.Services.Google.Dtos.Events;

public sealed record OrganizerDto
{
    /// <summary>The account itself organises the event.</summary>
    public bool Self { get; init; }
}
