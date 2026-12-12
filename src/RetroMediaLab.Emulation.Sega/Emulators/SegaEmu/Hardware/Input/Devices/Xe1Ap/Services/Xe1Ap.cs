namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Xe1Ap
{


    internal byte State;
    internal byte Counter;
    internal byte Latency;

    internal void Reset()
    {
        State = Th;
        Counter = LastCounter;
        Latency = 0;
    }

    internal byte Read(
        ushort buttons,
        short x,
        short y,
        short z)
    {
        int data = Counter switch
        {
            0 => (~buttons >> 10) & NibbleMask,

            1 => ((~buttons >> 4) & NibbleMask) &
                 ~((buttons >> 6) & 12),

            2 => (x >> 4) & NibbleMask,
            3 => (y >> 4) & NibbleMask,
            4 => 0,
            5 => (z >> 4) & NibbleMask,
            6 => x & NibbleMask,
            7 => y & NibbleMask,
            8 => 0,
            9 => z & NibbleMask,
            11 => (~buttons >> 6) & NibbleMask,
            _ => NibbleMask
        };

        if ((Counter & 1) != 0)
            data |= PhaseBit;

        if (Latency != 0)
        {
            if (Latency > 1)
                data |= Tr;

            Latency--;
        }
        else if (Counter < LastCounter)
        {
            Counter++;
            Latency = TransferLatency;
        }

        return (byte)data;
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        if ((data & Th) == 0 && (State & Th) != 0)
        {
            Counter = 0;
            Latency = TransferLatency;
        }

        State = data;
    }
}
