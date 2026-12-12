namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Gamepad
{


    internal byte State;
    internal byte Counter;
    internal byte Timeout;
    internal uint Latency;

    internal void Reset()
    {
        State = Th;
        Counter = 0;
        Timeout = 0;
        Latency = 0;
    }

    internal void Refresh()
    {
        if (Timeout++ > TimeoutLimit)
        {
            Counter = 0;
            Timeout = 0;
        }
    }

    internal void EndFrame(uint cycles)
    {
        Latency = Latency > cycles
            ? Latency - cycles
            : 0;
    }

    internal byte Read(ushort buttons, uint cycles)
    {
        uint data = (uint)State | DataMask;
        uint step = (uint)Counter | (data >> 6);

        if (cycles < Latency)
            step &= ~1u;

        uint pad = buttons;

        switch (step)
        {
            case 4:
                data &= ~(
                    ((pad >> 2) & ActionMask) |
                    ExtendedMask);
                break;

            case 7:
                data &= ~(
                    (pad & ActionMask) |
                    ((pad >> 8) & ExtendedMask));
                break;

            case 6:
                data &= ~((pad >> 2) & ActionMask);
                break;

            default:
                if ((step & 1) != 0)
                {
                    data &= ~(pad & DataMask);
                }
                else
                {
                    data &= ~(
                        (pad & DirectionMask) |
                        ((pad >> 2) & ActionMask) |
                        ForcedLowMask);
                }

                break;
        }

        return unchecked((byte)data);
    }

    internal void Write(
        byte data,
        byte mask,
        SegaInputDeviceType device,
        uint cycles)
    {
        if ((mask & Th) != 0)
        {
            data &= Th;
            Latency = 0;

            if (device == SegaInputDeviceType.Pad6Buttons &&
                Counter < MaximumCounter &&
                data != 0 &&
                State == 0)
            {
                Counter += CounterIncrement;
                Timeout = 0;
            }
        }
        else
        {
            data = Th;

            if (State == 0)
                Latency = unchecked(cycles + ReleaseLatency);
        }

        State = data;
    }
}
