namespace web.Services.SchoolCalendar;

/// <summary>The text was not an iCalendar file (e.g. a login page from an expired link).</summary>
public sealed class IcsFormatException(string message) : Exception(message);
