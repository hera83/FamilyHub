namespace web.Components.Ui;

/// <summary>
/// Decides when the on-screen keyboard is offered. Pure function – see KeyboardPolicyTests.
/// </summary>
public static class KeyboardPolicy
{
    public static KeyboardActivation Resolve(KeyboardMode mode, DeviceProfile device)
    {
        ArgumentNullException.ThrowIfNull(device);

        return mode switch
        {
            KeyboardMode.Off => new(false, false, KeyboardActivationReason.DisabledByUser),
            KeyboardMode.Always => new(true, false, KeyboardActivationReason.AlwaysOn),
            _ when !device.IsKnown => new(false, true, KeyboardActivationReason.DetectingDevice),
            _ when device.IsMobileOs => new(false, false, KeyboardActivationReason.DeviceHasOwnKeyboard),
            _ when !device.HasTouch => new(false, false, KeyboardActivationReason.NoTouchScreen),
            _ => new(true, true, KeyboardActivationReason.TouchScreenDetected),
        };
    }
}
