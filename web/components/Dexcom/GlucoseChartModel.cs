using System.Text;
using web.Managers.Glucose.Dtos;

namespace web.Components.Dexcom;

internal sealed record GlucoseChartModel
{
    public required double Top { get; init; }

    public required double Bottom { get; init; }

    /// <summary>The target range's edges, in percent from the top.</summary>
    public required double HighY { get; init; }

    public required double LowY { get; init; }

    public required IReadOnlyList<ChartDot> Dots { get; init; }

    public required IReadOnlyList<ChartTick> TimeTicks { get; init; }

    public required IReadOnlyList<ChartTick> ValueTicks { get; init; }

    /// <summary>SVG path data per level – one dot per reading ("M x y h0" draws a round dot with round line caps).</summary>
    public string DotPath(GlucoseLevel level)
    {
        var path = new StringBuilder();
        foreach (var dot in Dots.Where(d => d.Level == level))
        {
            path.Append('M').Append(GlucoseChartLayout.Number(dot.X)).Append(' ').Append(GlucoseChartLayout.Number(dot.Y)).Append("h0");
        }

        return path.ToString();
    }
}
