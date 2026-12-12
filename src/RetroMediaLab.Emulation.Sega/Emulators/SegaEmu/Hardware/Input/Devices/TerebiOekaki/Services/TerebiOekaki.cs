namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class TerebiOekaki
{


    internal byte Axis;
    internal byte Busy;

    internal void Reset()
    {
        Axis = 1;
        Busy = 1;
    }

    internal ushort Read(
        ushort buttons,
        short x,
        short y)
    {
        ushort result = unchecked((ushort)(
            (Busy != 0 ? BusyBit : 0) |
            unchecked((ushort)(Axis == 0 ? x : y))));

        if ((buttons & PenButton) == 0)
            result |= PenReleasedBit;

        Busy = 0;

        return result;
    }

    internal void Write(byte data)
    {
        Axis = (byte)((data & 1) ^ 1);
        Busy = 1;
    }
}
