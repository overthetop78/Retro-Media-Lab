namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Activator
{

    internal byte State;
    internal byte Counter;

    internal void Reset()
    {
        State = Th;
        Counter = 0;
    }

    internal byte Read(ushort sensors)
    {
        uint data = unchecked((ushort)~sensors);

        uint result =
            (uint)((State & ClockBit) << 1);

        result |= Counter switch
        {
            0 => InitialResponse,
            1 => (data << 2) & SensorMask,
            2 => (data >> 2) & SensorMask,
            3 => (data >> 6) & SensorMask,
            4 => (data >> 10) & SensorMask,
            _ => 0u
        };

        return (byte)result;
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        int changed = State ^ data;

        if ((changed & Th) != 0)
        {
            Counter = 0;
        }
        else if ((changed & ClockBit) != 0 &&
                 Counter < MaximumCounter)
        {
            Counter++;
        }

        State = data;
    }
}
