namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        private static void RunEnvelope(Slot slot, uint keyScale, uint sampleCounter, uint counterXc)
        {
            unchecked
            {
                uint cached = slot.EnvLevel;
                uint rawRate = slot.EnvRates[slot.EnvPhase];
                uint rate = Math.Min(31u, keyScale + rawRate);
                int waitBit = (int)((24u - Math.Min(24u, rate)) >> 1);
                int adjustment = rate < 24 && (rate & 1) != 0 ? 1 : 0;
                bool clock = (((counterXc | (counterXc >> adjustment)) >> (waitBit + adjustment)) & (rawRate != 0 ? 1u : 0u)) != 0;
                if (slot.EnvPhase == Attack && rawRate + keyScale >= 32) clock = false;
                if (clock)
                {
                    int increment = slot.EnvPhase == Attack ? ~(int)cached : 16;
                    uint maximumRate = Math.Max(24u, Math.Min(30u, rate));
                    int shift = (int)(((32u - maximumRate) >> 1) + (maximumRate & 1u & (sampleCounter >> (waitBit + 1))));
                    int value = (int)cached + (increment >> shift);
                    if (value > 0x3FF) value = 0x3FF;
                    if (value < 0) value = 0;
                    slot.EnvLevel = (uint)value;
                }
                // Mednafen intentionally tests the previous envelope level here.
                if (slot.EnvPhase == Decay1)
                {
                    if ((cached >> 5) == slot.DecayLevel) slot.EnvPhase = Decay2;
                }
                else if (slot.EnvPhase == Attack)
                {
                    if ((slot.AttackLoopLink && slot.InLoop) || (!slot.AttackLoopLink && cached == 0))
                        slot.EnvPhase = Decay1;
                }
            }
        }
    }
}
