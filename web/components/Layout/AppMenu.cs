using web.Components.Calendar;
using web.Components.Dexcom;
using web.Components.MealPlan;
using web.Components.School;
using web.Components.Ui;

namespace web.Components.Layout;

/// <summary>One menu in the navigation rail, e.g. "Madplan".</summary>
/// <param name="Title">Name in the navigation – one short word.</param>
/// <param name="Icon">The menu's icon in the navigation.</param>
/// <param name="Route">The menu's start page, e.g. "/madplan". Must match the page's route.</param>
public sealed record MenuItem(string Title, IconName Icon, string Route);

/// <summary>
/// The app's menus in navigation order, the cards on the home screen and the values beside the clock on the screen saver.
/// A new menu: add it here, give its pages a route under its own address, and register its services in Program.cs.
/// </summary>
public static class AppMenu
{
    /// <summary>Addresses that belong to the shell itself. A menu may not use them.</summary>
    public static IReadOnlyList<string> ReservedRoutes { get; } = ["/indstillinger", "/not-found", "/error", "/health", "/privacypolicy"];

    /// <summary>The menus between "Hjem" and "Indstillinger", in this order.</summary>
    public static IReadOnlyList<MenuItem> Items { get; } =
    [
        new("Kalender", IconName.Calendar, CalendarRoutes.Path),
        new("Skole", IconName.GraduationCap, SchoolRoutes.Path),
        new("Madplan", IconName.Utensils, MealPlanRoutes.Path),
        new("Dexcom", IconName.Droplet, DexcomRoutes.Path),
    ];

    /// <summary>The cards on the home screen, in the menus' order.</summary>
    public static IReadOnlyList<DashboardWidget> Widgets { get; } =
    [
        // "I dag" – the day's appointments.
        DashboardWidget.For<TodayWidget>(),
        // "Skole i dag" / "Skole i morgen" – when each child has finished.
        DashboardWidget.For<SchoolWidget>(),
        // "I aften" – today's dinner, from 06:00 until 19:00.
        DashboardWidget.For<TonightWidget>(),
        // "Blodsukker" – the reading right now, only while it is current (8 minutes).
        DashboardWidget.For<GlucoseWidget>(),
    ];

    /// <summary>What is shown in a ring beside the clock on the screen saver, in this order.</summary>
    public static IReadOnlyList<ScreenSaverItem> ScreenSaverItems { get; } =
    [
        // The glucose – quiet, like the clock.
        ScreenSaverItem.For<GlucoseSaverBubble>(),
    ];
}
