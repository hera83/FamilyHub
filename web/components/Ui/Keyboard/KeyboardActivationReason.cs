namespace web.Components.Ui;

/// <summary>Why the on-screen keyboard is (or is not) active on a screen.</summary>
public enum KeyboardActivationReason
{
    DisabledByUser,
    AlwaysOn,
    DetectingDevice,
    DeviceHasOwnKeyboard,
    NoTouchScreen,
    TouchScreenDetected,
}
