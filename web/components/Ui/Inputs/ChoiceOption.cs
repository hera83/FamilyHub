namespace web.Components.Ui;

/// <summary>An option in <see cref="HubChoice{TValue}"/>.</summary>
public sealed record ChoiceOption<TValue>(TValue Value, string Label, IconName? Icon = null, bool Disabled = false);
