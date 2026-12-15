namespace web.Components.Layout;

/// <summary>How much room a widget takes on the home screen grid.</summary>
public enum WidgetSize
{
    /// <summary>One column – a number, a status, the next event.</summary>
    Small,

    /// <summary>One column, room for a short list (default).</summary>
    Medium,

    /// <summary>Two columns – e.g. the week's meal plan.</summary>
    Large,

    /// <summary>Full width.</summary>
    Full,
}
