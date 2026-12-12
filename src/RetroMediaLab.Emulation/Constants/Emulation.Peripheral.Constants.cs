namespace RetroMediaLab.Emulation.Constants;

internal static class EmulationPeripheralConstants
{
    internal const string InvalidInputSource = "Invalid peripheral input source '{0}'.";
    internal const char ChordSeparator = '+';
    internal const string ModifierCtrl = "ctrl", ModifierControl = "control", ModifierAlt = "alt", ModifierShift = "shift", ModifierMaj = "maj";
    internal const string MouseLeft = "Left", MouseRight = "Right", MouseMiddle = "Middle";
    internal const string MouseExtended1 = "XButton1", MouseExtended2 = "XButton2";
    internal const string MouseWheelLeft = "WheelLeft", MouseWheelRight = "WheelRight";
    internal const string MouseLeftLower = "left", MouseRightLower = "right", MouseMiddleLower = "middle";
    internal const string MouseExtended1Lower = "xbutton1", MouseExtended2Lower = "xbutton2";
    internal const string MouseWheelUpLower = "wheelup", MouseWheelDownLower = "wheeldown";
    internal const string MouseWheelLeftLower = "wheelleft", MouseWheelRightLower = "wheelright";
    internal const string AxisRequiresPointer = "Axis '{0}' does not belong to a pointing peripheral.";
    internal const string InvalidAxisSource = "Invalid axis source '{0}' for axis '{1}'.";
    internal const string UnknownAxisDirection = "Unknown axis direction command '{0}'.";
    internal const string LeftStickX = "LeftStickX";
    internal const string LeftStickY = "LeftStickY";
    internal const string RightStickX = "RightStickX";
    internal const string RightStickY = "RightStickY";
    internal const string SystemPointerX = "Mouse:X";
    internal const string SystemPointerY = "Mouse:Y";
    internal const string ChildPortSeparator = "/";
    internal const string FixedPeripheral = "Port '{0}' has a fixed peripheral.";
    internal const string IncompatiblePeripheral = "Peripheral '{0}' is incompatible with port '{1}'.";
    internal const string AxisInversionUnsupported = "Axis '{0}' does not support inversion.";
    internal const string PointerSettingsUnsupported = "Peripheral '{0}' does not support system pointer settings.";
    internal const string RootPortHasParent = "Root port '{0}' declares a parent.";
    internal const string DuplicatePort = "Duplicate peripheral port identifier '{0}'.";
    internal const string UnknownPeripheral = "Unknown peripheral '{0}' declared by port '{1}'.";
    internal const string RecursiveTopology = "Recursive peripheral topology detected for '{0}' on port '{1}'.";
    internal const string UndeclaredPeripheral = "Peripheral '{0}' is not declared as compatible with port '{1}'.";
}
