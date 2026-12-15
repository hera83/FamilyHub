namespace web.Components.School;

/// <summary>The school menu's addresses.</summary>
public static class SchoolRoutes
{
    public const string Path = "/skole";
    public const string SettingsPath = "/skole/indstillinger";
    public const string EditorRoute = "/skole/indstillinger/{Id:guid}";

    public static string EditorHref(Guid id) => $"skole/indstillinger/{id}";
}
