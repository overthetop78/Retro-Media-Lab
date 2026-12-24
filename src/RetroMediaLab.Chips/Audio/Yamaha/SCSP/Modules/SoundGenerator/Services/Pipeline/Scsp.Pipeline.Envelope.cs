namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void ChangeEnvelopeState(Slot slot, EnvelopeState newState)
    {
        unchecked
        {
            slot.State.Envelope = newState;
            slot.State.StepCount = 0;
        }
    }

    private int NeedEnvelopeStep(int effectiveRate, uint sampleCounter, Slot slot)
    {
        unchecked
        {
            if (sampleCounter == 0)
                return 0;

            if (effectiveRate == 0 || effectiveRate == 1)
            {
                return 0;
            }
            else if (effectiveRate >= PipelineFastEnvelopeRate)
            {
                if ((sampleCounter & 1) == 0)
                {
                    slot.State.EnvelopeStepsTaken++;
                    return 1;
                }
                else
                    return 0;
            }
            else
            {
                int pos = effectiveRate - 2;

                int result = 0;

                int value = EnvelopeTable[pos, slot.State.StepCount];
                if (value == EffectiveRateEnd)
                {
                    slot.State.StepCount = 0;
                    value = EnvelopeTable[pos, 0];
                }

                if (sampleCounter % value == 0)
                {
                    result = 1;

                    slot.State.EnvelopeStepsTaken++;
                    slot.State.StepCount++;

                    if (EnvelopeTable[pos, slot.State.StepCount] == EffectiveRateEnd)
                        slot.State.StepCount = 0;
                }

                return result;
            }
        }
    }

    private int GetRate(Slot slot, int rate)
    {
        unchecked
        {
            if (rate == 0)
                return 0;

            int result = 0;

            if (slot.Regs.Krs == PipelineKeyScaleDisabled)
                result = rate * 2;
            else
            {
                result = (slot.Regs.Krs * 2) + (rate * 2) + ((slot.Regs.Fns >> 9) & 1);
                result = (8 ^ slot.Regs.Oct) + (result - 8);
            }

            if (result <= 0)
                return 0;

            if (result >= PipelineMaximumEnvelopeRate)
                return PipelineMaximumEnvelopeRate;

            return result;
        }
    }

    private void DoDecay(Slot slot, int rateIn)
    {
        unchecked
        {
            int rate = GetRate(slot, rateIn);
            int sampleMod4 = (int)(slot.State.EnvelopeStepsTaken & PipelineEnvelopeStepPhaseMask);
            int decayRate;

            if (rate <= PipelineFastEnvelopeRate)
                decayRate = DecayRateTable[0, sampleMod4];
            else
                decayRate = DecayRateTable[rate - PipelineFastEnvelopeRate, sampleMod4];

            if (NeedEnvelopeStep(rate, slot.State.SampleCounter, slot) != 0)
            {
                if (slot.State.Attenuation < PipelineInactiveAttenuation)
                    slot.State.Attenuation = (ushort)(slot.State.Attenuation + decayRate);
            }
        }
    }

    private short ApplyVolume(ushort tl, ushort slotAtt, short s)
    {
        unchecked
        {
            uint tlAtt = (uint)(tl * 4);
            uint attClipped = 0;
            int sampleAtt = 0;
            uint shift = 0;

            tlAtt += slotAtt;

            attClipped = tlAtt;
            attClipped &= 0x3f;
            attClipped ^= 0x7f;
            attClipped += 1;

            sampleAtt = (int)((uint)s * attClipped);
            shift = tlAtt >> 6;

            sampleAtt >>= (int)Math.Min(shift + 7, PipelineMaximumVolumeShift);

            return (short)sampleAtt;
        }
    }

}
