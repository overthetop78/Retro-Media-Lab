using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
public sealed partial class Cdd : IDisposable
{
    private void cdd_reset()
    {
        unchecked
        {
            cdd.latency = unchecked((uint)(0));
            cdd.index = 0;
            cdd.lba = 0;
            cdd.status = unchecked((byte)(((cdd.loaded != 0) ? 9 : 11)));
            cdd.pending = unchecked((byte)(0));
            cdd.fader[(int)(0)] = (cdd.fader[(int)(1)] = unchecked((ushort)(1024)));
            cdd.audio[(int)(0)] = (cdd.audio[(int)(1)] = unchecked((short)(0)));
        }
    }

    public void Initialize(int sampleRate) => _output.SetRates(44100, sampleRate);
    public void Reset() => cdd_reset();
}
