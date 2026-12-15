namespace web.Components.Layout;

/// <summary>
/// Where the secondary bubble sits (e.g. the glucose in its ring): <see cref="LeftPercent"/> is its left edge in percent
/// of the screen width; <see cref="TopPercent"/> works like the clock's (the bubble is pulled up by the same percent of itself).
/// </summary>
public readonly record struct ScreenSaverBubblePosition(double LeftPercent, double TopPercent);
