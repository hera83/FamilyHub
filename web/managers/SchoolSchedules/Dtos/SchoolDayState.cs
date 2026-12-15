namespace web.Managers.SchoolSchedules.Dtos;

public enum SchoolDayState
{
    /// <summary>No lessons that day, or the last one is over – "Har fri".</summary>
    Free,

    /// <summary>The first lesson hasn't started yet – "Møder 08:15".</summary>
    BeforeFirst,

    /// <summary>In a lesson – "Fri 14:15".</summary>
    InLesson,

    /// <summary>Between two lessons – "Pause til 10:15".</summary>
    Break,
}
