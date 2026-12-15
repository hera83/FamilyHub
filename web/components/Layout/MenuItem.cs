using web.Components.Ui;

namespace web.Components.Layout;

/// <summary>One menu in the navigation rail, e.g. "Madplan".</summary>
/// <param name="Title">Name in the navigation – one short word.</param>
/// <param name="Icon">The menu's icon in the navigation.</param>
/// <param name="Route">The menu's start page, e.g. "/madplan". Must match the page's route.</param>
public sealed record MenuItem(string Title, IconName Icon, string Route);
