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
                uint rawRate = slot.EnvRates[(int)slot.EnvPhase];
                uint rate = Math.Min(EnvelopeRateMaximum, keyScale + rawRate);
                int waitBit = (int)((EnvelopeClockRateFloor - Math.Min(EnvelopeClockRateFloor, rate)) >> 1);
                int adjustment = rate < EnvelopeClockRateFloor && (rate & 1) != 0 ? 1 : 0;
                bool clock = (((counterXc | (counterXc >> adjustment)) >> (waitBit + adjustment)) & (rawRate != 0 ? 1u : 0u)) != 0;
                if (slot.EnvPhase == EnvelopePhase.Attack && rawRate + keyScale >= EnvelopeRateCount) clock = false;
                if (clock)
                {
                    int increment = slot.EnvPhase == EnvelopePhase.Attack ? ~(int)cached : EnvelopeDecayIncrement;
                    uint maximumRate = Math.Max(EnvelopeClockRateFloor, Math.Min(EnvelopeRateStepCeiling, rate));
                    int shift = (int)(((EnvelopeRateCount - maximumRate) >> 1) + (maximumRate & 1u & (sampleCounter >> (waitBit + 1))));
                    int value = (int)cached + (increment >> shift);
                    if (value > EnvelopeMaximum) value = EnvelopeMaximum;
                    if (value < 0) value = 0;
                    slot.EnvLevel = (uint)value;
                }
                // Mednafen intentionally tests the previous envelope level here.
                if (slot.EnvPhase == EnvelopePhase.Decay1)
                {
                    if ((cached >> 5) == slot.DecayLevel) slot.EnvPhase = EnvelopePhase.Decay2;
                }
                else if (slot.EnvPhase == EnvelopePhase.Attack)
                {
                    if ((slot.AttackLoopLink && slot.InLoop) || (!slot.AttackLoopLink && cached == 0))
                        slot.EnvPhase = EnvelopePhase.Decay1;
                }
            }
        }
    }
}
