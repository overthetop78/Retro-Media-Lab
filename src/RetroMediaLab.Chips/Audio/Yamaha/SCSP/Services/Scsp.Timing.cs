using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void RunNewSample(out int outputLeft, out int outputRight)
    {
        short left = 0, right = 0;
        short cdLeft = 0, cdRight = 0;
        _registers.ReadExternalSample?.Invoke(out cdLeft, out cdRight);

        UpdateTimers(1);
        GenerateSample(_ringBase, _ringLength, ref left, ref right, _masterVolume, cdLeft, cdRight);

        outputLeft = left;
        outputRight = right;
        UpdateMonitor();
    }

    public bool ExecuteNewScspMixer(int cycles, out int left, out int right)
    {
        left = right = 0;
        int remaining = _legacyNewCycles - cycles;
        bool generated = remaining < 0;
        if (generated)
        {
            RunNewSample(out left, out right);
            remaining += 512;
        }
        _legacyNewCycles = remaining;
        return generated;
    }

    public void Execute()
    {
        if (!_useNewScsp)
            UpdateMonitor();

        if (_registers.WriteMidiOutput is { } writeMidiOutput)
        {
            while (_midiOutputCount > 0)
                writeMidiOutput(ReadMidiOutput());
        }
    }
}
