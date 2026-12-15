namespace web.Services.SchoolCalendar;

/// <summary>Why a calendar link could not be read – the screen shows it with an InfoBox or under the field, never as a toast.</summary>
public enum SchoolCalendarProblem
{
    None,

    /// <summary>The school's server could not be reached (or answered too slowly).</summary>
    Offline,

    /// <summary>The server refused or didn't know the link – usually a link that has expired.</summary>
    Rejected,

    /// <summary>The answer wasn't a calendar – e.g. a login page.</summary>
    NotCalendar,

    /// <summary>Not an http(s) or webcal address.</summary>
    InvalidLink,
}
