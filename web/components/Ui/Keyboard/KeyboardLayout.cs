namespace web.Components.Ui;

public sealed record KeyboardLayout(KeyboardLayoutKind Kind, IReadOnlyList<KeyboardLayer> Layers, bool IsCompact);
