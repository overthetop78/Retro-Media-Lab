namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal static class SegaInputConstants
{
    internal const int ContextByteCount = 226;
    internal const byte ContextVersion = 2;
    internal const int PortCount = 2;
    internal const int DeviceCount = 8;
    internal const int AnalogInputCount = DeviceCount * 2;
    internal const int IoRegisterCount = 16;
    internal const byte AutomaticPadSelection = 3;
    internal const byte MegaDrivePadTypeMask = 1;
}
