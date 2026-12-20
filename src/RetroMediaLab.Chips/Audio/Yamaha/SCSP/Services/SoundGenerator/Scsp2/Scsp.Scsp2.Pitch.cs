namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void UpdateScsp2SlotAddress(ref Scsp2Slot slot)
    {
        if (slot.Pcm8)
            slot.Start &= ~1u;
        slot.Start &= SoundRamMask;
        slot.SampleBase = slot.Start;
        uint maxSamples = SoundRamMask - slot.Start;
        if (slot.Pcm8)
            maxSamples >>= 1;
        slot.LoopStart = Math.Min(slot.LoopStart, maxSamples);
        slot.LoopEnd = Math.Min(slot.LoopEnd, maxSamples);
        slot.ShiftedLoopStart = slot.LoopStart << Scsp2FractionBits;
        slot.ShiftedLoopEnd = ((slot.LoopEnd + 1) << Scsp2FractionBits) - 1;
        slot.ShiftedLoopLength = unchecked(slot.ShiftedLoopEnd - slot.ShiftedLoopStart + 1);
    }

}
