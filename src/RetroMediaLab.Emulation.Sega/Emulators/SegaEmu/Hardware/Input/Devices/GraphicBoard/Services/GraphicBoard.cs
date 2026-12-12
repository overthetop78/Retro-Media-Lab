namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class GraphicBoard
{


    internal byte State;
    internal byte Counter;

    internal void Reset()
    {
        State = IdleState;
        Counter = 0;
    }

    internal byte Read(
        ushort buttons,
        short x,
        short y)
    {
        if ((State & Tr) != 0)
            return BusyResponse;

        int data = (Counter & PhaseMask) switch
        {
            0 => ~buttons,
            1 or 2 => NibbleMask,
            3 => x >> 4,
            4 => x,
            5 => y >> 4,
            6 => y,
            _ => NibbleMask
        };

        return (byte)(
            (State & ~0x1f) | (data & NibbleMask));
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        int changed = State ^ data;

        if ((changed & Tr) != 0)
            Counter = 0;
        else if ((changed & Th) != 0)
            Counter = unchecked((byte)(Counter + 1));

        State = data;
    }
}
