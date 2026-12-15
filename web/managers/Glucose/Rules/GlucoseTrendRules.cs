using web.Managers.Glucose.Dtos;

namespace web.Managers.Glucose.Rules;

/// <summary>How a trend is shown: the same words and arrows on the Dexcom page, the home screen card and the screen saver.</summary>
public static class GlucoseTrendRules
{
    extension(GlucoseTrend trend)
    {
        /// <summary>The Danish words for the trend – for a line of text or a screen reader.</summary>
        public string Label() => trend switch
        {
            GlucoseTrend.DoubleUp => "Stiger meget hurtigt",
            GlucoseTrend.SingleUp => "Stiger hurtigt",
            GlucoseTrend.FortyFiveUp => "Stiger",
            GlucoseTrend.Flat => "Stabil",
            GlucoseTrend.FortyFiveDown => "Falder",
            GlucoseTrend.SingleDown => "Falder hurtigt",
            GlucoseTrend.DoubleDown => "Falder meget hurtigt",
            GlucoseTrend.RateOutOfRange => "Ændrer sig for hurtigt til at måle",
            _ => "Ukendt retning",
        };

        /// <summary>The usual Dexcom arrow (↑↑ ↑ ↗ → ↘ ↓ ↓↓). Empty when there is no trend.</summary>
        public string Arrow() => trend switch
        {
            GlucoseTrend.DoubleUp => "↑↑",
            GlucoseTrend.SingleUp => "↑",
            GlucoseTrend.FortyFiveUp => "↗",
            GlucoseTrend.Flat => "→",
            GlucoseTrend.FortyFiveDown => "↘",
            GlucoseTrend.SingleDown => "↓",
            GlucoseTrend.DoubleDown => "↓↓",
            _ => "",
        };
    }
}
