namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class SportsPad
{


    internal byte State;
    internal byte Counter;

    internal void Reset()
    {
        State = Th;
        Counter = 0;
    }

    internal byte Read(
        ushort buttons,
        short x,
        short y)
    {
        int result = ~(buttons & ButtonMask) & OutputMask;

        result |= (Counter & PhaseMask) switch
        {
            1 => (x >> 4) & NibbleMask,
            2 => x & NibbleMask,
            3 => (y >> 4) & NibbleMask,
            _ => y & NibbleMask
        };

        return (byte)result;
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        if (((data ^ State) & Th) != 0)
            Counter = unchecked((byte)(Counter + 1));

        State = data;
    }
}
