using web.Data.Models;

namespace web.Components.Ui;

public static class MemberColors
{
    /// <summary>CSS token suffix: <c>var(--hub-person-{name})</c>.</summary>
    public static string CssName(MemberColor color) => color.ToString().ToLowerInvariant();

    public static string CssVariable(MemberColor color) => $"var(--hub-person-{CssName(color)})";

    public static string DanishName(MemberColor color) => color switch
    {
        MemberColor.Sage => "Salvie",
        MemberColor.Sky => "Himmelblå",
        MemberColor.Terracotta => "Terrakotta",
        MemberColor.Sand => "Sand",
        MemberColor.Plum => "Blomme",
        MemberColor.Rose => "Rosa",
        MemberColor.Teal => "Petrol",
        MemberColor.Stone => "Sten",
        _ => color.ToString(),
    };
}
