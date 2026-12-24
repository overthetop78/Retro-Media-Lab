namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void UpdateScsp2SlotAddress(ref Scsp2Slot slot)
    {
        uint sampleBase = slot.Start & SoundRamMask;
        if (!slot.Pcm8)
            sampleBase &= ~1u;
        slot.SampleBase = sampleBase;

        uint maxSamples = SoundRamMask - sampleBase;
        if (!slot.Pcm8)
            maxSamples >>= 1;
        uint loopStart = Math.Min(slot.LoopStart, maxSamples);
        uint loopEnd = Math.Min(slot.LoopEnd, maxSamples);
        slot.ShiftedLoopStart = loopStart << Scsp2FractionBits;
        slot.ShiftedLoopEnd = ((loopEnd + 1) << Scsp2FractionBits) - 1;
        slot.ShiftedLoopLength = loopStart <= loopEnd
            ? (loopEnd - loopStart + 1) << Scsp2FractionBits
            : 0;
    }
}
