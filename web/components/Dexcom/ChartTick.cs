namespace web.Components.Dexcom;

/// <summary>A label on an axis: <see cref="Position"/> in percent (X for times, Y from the top for values).</summary>
internal sealed record ChartTick(double Position, string Label, bool Strong = false);
