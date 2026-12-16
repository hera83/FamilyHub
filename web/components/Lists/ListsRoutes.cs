namespace web.Components.Lists;

/// <summary>The lists' addresses.</summary>
public static class ListsRoutes
{
    public const string Path = "/lister";

    /// <summary>One list: "/lister/{id}".</summary>
    public const string ListPath = "/lister/{Id:guid}";

    public static string For(Guid id) => $"{Path}/{id}";
}
