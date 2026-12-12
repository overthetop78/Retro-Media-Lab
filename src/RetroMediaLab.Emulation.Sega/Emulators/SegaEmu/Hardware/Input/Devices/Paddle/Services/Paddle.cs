namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Paddle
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
        short position,
        bool automaticToggle)
    {
        byte result = unchecked(
            (byte)(~(buttons & ButtonMask) & OutputMask));

        if (automaticToggle)
        {
            if (++Counter > ToggleDelay)
            {
                Counter = 0;
                State ^= Th;
            }
        }

        if ((State & Th) != 0)
        {
            result |= (byte)(
                (position >> 4) & NibbleMask);
        }
        else
        {
            result |= (byte)(position & NibbleMask);
            result &= unchecked((byte)~Tr);
        }

        return result;
    }

    internal void Write(byte data, byte mask)
    {
        State = (byte)((State & ~mask) | (data & mask));
    }
}
