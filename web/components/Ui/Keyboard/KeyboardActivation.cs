namespace web.Components.Ui;

/// <summary>The resolved keyboard behaviour for one screen.</summary>
/// <param name="Enabled">The keyboard may appear at all.</param>
/// <param name="RequireTouchInteraction">
/// Only appear when the field was tapped with a finger/pen. This is what keeps it away on a
/// laptop with a touch screen while you use the trackpad and physical keyboard.
/// </param>
public sealed record KeyboardActivation(bool Enabled, bool RequireTouchInteraction, KeyboardActivationReason Reason);
