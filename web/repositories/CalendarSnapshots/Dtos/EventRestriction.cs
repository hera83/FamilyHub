namespace web.Repositories.CalendarSnapshots.Dtos;

public enum EventRestriction
{
    None,

    /// <summary>An invitation from someone else. Only the organiser may change it.</summary>
    Invitation,

    /// <summary>Made by Google itself (birthdays from Contacts, events from Gmail) or locked by the calendar.</summary>
    Locked,
}
