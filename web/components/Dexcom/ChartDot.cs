using web.Managers.Glucose.Dtos;

namespace web.Components.Dexcom;

/// <summary>A reading's place in the graph: X and Y in percent of the plot (0,0 = top left).</summary>
internal sealed record ChartDot(double X, double Y, GlucoseLevel Level);
