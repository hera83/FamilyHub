namespace web.Components.Ui;

internal static class ToneExtensions
{
    public static string CssName(this HubTone tone) => tone.ToString().ToLowerInvariant();

    public static IconName DefaultIcon(this HubTone tone) => tone switch
    {
        HubTone.Success => IconName.CheckCircle,
        HubTone.Warning => IconName.AlertTriangle,
        HubTone.Danger => IconName.AlertCircle,
        _ => IconName.Info,
    };
}
