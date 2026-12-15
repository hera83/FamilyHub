namespace web.Repositories.SchoolSchedules.Dtos;

public enum PeriodKind
{
    /// <summary>A lesson – "3. time". Has a cell for every school day.</summary>
    Lesson,

    /// <summary>A break – "Frikvarter". Shown as a band across the whole week.</summary>
    Break,
}
