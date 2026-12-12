namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Mouse
{

    internal byte State;
    internal byte Counter;
    internal byte Wait;

    internal void Reset()
    {
        State = Th | Tr;
        Counter = 0;
        Wait = 0;
    }

    internal byte Read(
        ushort buttons,
        short x,
        short y)
    {
        int result = Counter switch
        {
            0 => 0,
            1 => Identification,
            2 or 3 => NibbleMask,
            4 => (x < 0 ? 1 : 0) |
                 (y < 0 ? 2 : 0),
            5 => (buttons >> 4) & NibbleMask,
            6 => (x >> 4) & NibbleMask,
            7 => x & NibbleMask,
            8 => (y >> 4) & NibbleMask,
            9 => y & NibbleMask,
            _ => 0
        };

        if (Wait != 0)
        {
            Wait--;
            result |= (~State & Tr) >> 1;
        }
        else
        {
            result |= (State & Tr) >> 1;
        }

        return (byte)result;
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        int changed = State ^ data;

        if ((changed & Tr) != 0)
        {
            if (Counter > 0 && Counter < LastCounter)
                Counter++;

            Wait = WaitDuration;
        }

        if ((changed & Th) != 0)
            Counter = (byte)((State >> 6) & 1);

        State = data;
    }
}
