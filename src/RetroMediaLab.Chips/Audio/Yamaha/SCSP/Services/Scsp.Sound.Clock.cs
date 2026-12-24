namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public uint CyclesUntilSample => SoundSampleCycleCount - _scspSampleTimer;

    public uint ExecuteScspCycles(uint cycles)
    {
        uint sampleCount = 0;
        uint cyclesLeft = cycles;
        while (cyclesLeft > 0)
        {
            uint sliceCycles = Math.Min(cyclesLeft, SoundSampleCycleCount - _scspSampleTimer);

            _scspSampleTimer += sliceCycles;
            uint samples = _scspSampleTimer >> SoundSampleCycleBits;
            _scspSampleTimer &= SoundSampleCycleMask;
            cyclesLeft -= sliceCycles;
            sampleCount += samples;

            UpdateTimers(samples);
        }

        return sampleCount;
    }
}
