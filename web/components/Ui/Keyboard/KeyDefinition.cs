namespace web.Components.Ui;

public sealed record KeyDefinition
{
    public required KeyKind Kind { get; init; }

    /// <summary>Text inserted by a Character key, e.g. "q" or ".dk".</summary>
    public string? Text { get; init; }

    /// <summary>Label when it differs from <see cref="Text"/>.</summary>
    public string? Label { get; init; }

    public IconName? Icon { get; init; }

    /// <summary>Relative width – 1 is a normal letter key.</summary>
    public double Width { get; init; } = 1;

    public string? TargetLayer { get; init; }

    public string? AriaLabel { get; init; }

    /// <summary>Single letters follow shift/caps lock.</summary>
    public bool IsLetter => Kind == KeyKind.Character && Text is { Length: 1 } text && char.IsLetter(text[0]);
}
