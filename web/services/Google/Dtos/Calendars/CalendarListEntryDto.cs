namespace web.Services.Google.Dtos.Calendars;

/// <summary>A calendar the account can see.</summary>
public sealed record CalendarListEntryDto
{
    public string? Id { get; init; }

    public string? Summary { get; init; }

    /// <summary>The name the account itself has given the calendar.</summary>
    public string? SummaryOverride { get; init; }

    /// <summary>owner, writer, reader or freeBusyReader.</summary>
    public string? AccessRole { get; init; }

    public bool Primary { get; init; }

    public bool Selected { get; init; }

    public bool Hidden { get; init; }
}
