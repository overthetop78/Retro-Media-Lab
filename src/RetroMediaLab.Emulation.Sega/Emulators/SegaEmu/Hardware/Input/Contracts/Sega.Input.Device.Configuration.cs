namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed record SegaInputDeviceConfiguration(
    byte AutomaticPadType = (byte)SegaInputDeviceType.Pad2Buttons,
    byte PrimaryDevice = (byte)SegaInputDeviceType.None,
    bool AdditionalPads = false);
