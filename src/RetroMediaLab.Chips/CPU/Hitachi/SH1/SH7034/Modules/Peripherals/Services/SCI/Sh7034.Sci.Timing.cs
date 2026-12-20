using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    public void RunOnchipCycles(int cycles, ISerialDevice device)
    {
        TickTimerFast(3, cycles);
        TickTimerFast(4, cycles);
        ref SerialChannel serial = ref _sci[0];
        while (cycles > 0)
        {
            if ((serial.Ssr & SciTend) != 0)
            {
                serial.SerialClockCounter = 0;
                return;
            }

            Debug.Assert((serial.Smr & 3) < 2);
            int period = (serial.Brr + 1) * 4 + 1;
            int remaining = Math.Max(1, period - serial.SerialClockCounter);
            if (cycles < remaining)
            {
                serial.SerialClockCounter += cycles;
                return;
            }

            cycles -= remaining;
            serial.SerialClockCounter += remaining;
            if ((serial.Scr & (SciTe | SciRe)) == (SciTe | SciRe))
            {
                ReceiveSerialBit(device.GetSerialBit(), 0);
                device.SetSerialBit(TransmitSerialBit(0));
            }

            serial.SerialClockCounter = 0;
        }
    }
}
