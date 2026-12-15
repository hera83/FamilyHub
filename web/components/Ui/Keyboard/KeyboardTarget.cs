namespace web.Components.Ui;

/// <summary>The field the keyboard currently serves, translated into keyboard terms.</summary>
public sealed record KeyboardTarget(KeyboardLayoutKind Layout, bool Multiline, string EnterLabel, string? FieldLabel)
{
    public static KeyboardTarget From(KeyboardFieldInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);

        var layout = (info.Layout ?? "").ToLowerInvariant() switch
        {
            "email" => KeyboardLayoutKind.Email,
            "url" => KeyboardLayoutKind.Url,
            "phone" => KeyboardLayoutKind.Phone,
            "numeric" => KeyboardLayoutKind.Numeric,
            "decimal" => KeyboardLayoutKind.Decimal,
            _ => KeyboardLayoutKind.Text,
        };

        return new KeyboardTarget(layout, info.Multiline, ResolveEnterLabel(info), string.IsNullOrWhiteSpace(info.Label) ? null : info.Label.Trim());
    }

    /// <summary>Danish label for the Enter key. Empty = show the ↵ icon.</summary>
    internal static string ResolveEnterLabel(KeyboardFieldInfo info)
    {
        if (!string.IsNullOrWhiteSpace(info.EnterLabel))
        {
            return info.EnterLabel.Trim();
        }

        if (info.Multiline)
        {
            return "";
        }

        return (info.EnterKeyHint ?? "").ToLowerInvariant() switch
        {
            "next" => "Næste",
            "previous" => "Forrige",
            "search" => "Søg",
            "go" => "Gå",
            "send" => "Send",
            "enter" => "",
            _ => "Færdig",
        };
    }
}
