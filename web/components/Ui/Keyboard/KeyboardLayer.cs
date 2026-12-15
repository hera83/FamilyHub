namespace web.Components.Ui;

public sealed record KeyboardLayer(string Name, IReadOnlyList<IReadOnlyList<KeyDefinition>> Rows);
