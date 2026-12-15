namespace web.Data.Models;

/// <summary>The household: one row with its name. The members are in <see cref="FamilyMember"/>.</summary>
public class Household : EntityBase
{
    public const int MaxNameLength = 40;

    /// <summary>E.g. "Familien Hansen", shown in the greeting on the home screen.</summary>
    public string Name { get; set; } = string.Empty;
}
