namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class SegaInputState
{
    internal readonly byte[] system = new byte[SegaInputConstants.PortCount];
    internal readonly byte[] dev = new byte[SegaInputConstants.DeviceCount];
    internal readonly ushort[] pad = new ushort[SegaInputConstants.DeviceCount];
    internal readonly short[] analog = new short[SegaInputConstants.AnalogInputCount];
    internal int x_offset;
    internal int y_offset;
}