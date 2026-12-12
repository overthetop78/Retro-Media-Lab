namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal static partial class Menacer
{
    internal static byte Read(ushort buttons)
    {
        uint data = (uint)buttons >> 4;
        return (byte)((data & FixedButtons) | ((data >> 1) & SwappedButtonOne) | ((data << 1) & SwappedButtonTwo) | Th);
    }
}
