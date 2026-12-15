namespace web.Components.Layout;

/// <summary>Where the clock sits on the screen saver, in percent of the screen (0 = left/top, 100 = right/bottom).</summary>
public readonly record struct ScreenSaverPosition(double LeftPercent, double TopPercent);
