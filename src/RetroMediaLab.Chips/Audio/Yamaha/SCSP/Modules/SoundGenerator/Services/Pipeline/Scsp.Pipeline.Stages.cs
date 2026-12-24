using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void AdvancePipelinePitch(Slot slot)
    {
        unchecked
        {
            int oct = slot.Regs.Oct ^ 8;
            uint fns = (uint)(slot.Regs.Fns ^ 0x400);
            uint phaseIncrement = fns << oct;
            int plfoVal = 0;
            int plfoShifted = 0;

            if (slot.Regs.LfoReset != 0)
            {
                slot.State.LfoCounter = 0;
                slot.State.LfoPos = 0;
            }

            if (slot.State.Attenuation > PipelineInactiveAttenuation)
                return;

            if (slot.Regs.LfoReset == 0 && slot.State.LfoCounter % PipelineLfoPeriodTable[slot.Regs.Lfof] == 0)
            {
                slot.State.LfoCounter = 0;
                slot.State.LfoPos++;

                if (slot.State.LfoPos > PipelineLfoPhaseMask)
                    slot.State.LfoPos = 0;
            }

            if (slot.Regs.Plfows == 0)
                plfoVal = _plfoSawTable[slot.State.LfoPos];
            else if (slot.Regs.Plfows == 1)
                plfoVal = _plfoSquareTable[slot.State.LfoPos];
            else if (slot.Regs.Plfows == 2)
                plfoVal = _plfoTriTable[slot.State.LfoPos];
            else if (slot.Regs.Plfows == 3)
                plfoVal = _plfoNoiseTable[slot.State.LfoPos];

            plfoShifted = slot.Regs.Plfos == 0
                ? 0
                : (plfoVal << slot.Regs.Plfos) >> 2;

            slot.State.WaveformPhaseValue &= PipelinePhaseFractionMask;
            slot.State.WaveformPhaseValue += (int)(phaseIncrement + (uint)plfoShifted);
        }
    }

    private void AdvancePipelineSampleAddress(Slot slot)
    {
        unchecked
        {
            int mdOut = 0;
            int sampleDelta = slot.State.WaveformPhaseValue >> PipelinePhaseFractionBits;

            if (slot.State.Attenuation > PipelineInactiveAttenuation)
                return;

            if (slot.Regs.Mdl != 0)
            {

                int xSel = GetPipelineModulationStackIndex(slot, slot.Regs.Mdxsl);
                int ySel = GetPipelineModulationStackIndex(slot, slot.Regs.Mdysl);
                short xd = (short)_soundStack[xSel];
                short yd = (short)_soundStack[ySel];

                int zd = (xd + yd) / 2;

                ushort shift = (ushort)(0xF - slot.Regs.Mdl);
                zd >>= shift;

                mdOut = zd;
            }

            if (slot.Regs.Lpctl == 0)
            {
                slot.State.SampleOffset += sampleDelta;

                if (slot.State.SampleOffset >= slot.Regs.Lea)
                    slot.State.Attenuation = PipelineEnvelopeMaximum;
            }
            else if (slot.Regs.Lpctl == 1)
            {
                slot.State.SampleOffset += sampleDelta;

                if (slot.State.SampleOffset >= slot.Regs.Lea)
                    slot.State.SampleOffset = slot.Regs.Lsa;
            }
            else if (slot.Regs.Lpctl == 2)
            {
                if (slot.State.Backwards == 0)
                    slot.State.SampleOffset += sampleDelta;
                else
                    slot.State.SampleOffset -= sampleDelta;

                if (slot.State.Backwards == 0)
                {
                    if (slot.State.SampleOffset >= slot.Regs.Lea)
                    {
                        slot.State.SampleOffset = slot.Regs.Lea;
                        slot.State.Backwards = 1;
                    }
                }
                else
                {

                    if (slot.State.SampleOffset <= slot.Regs.Lsa)
                        slot.State.SampleOffset = slot.Regs.Lea;
                }
            }
            else if (slot.Regs.Lpctl == 3)
            {
                if (slot.State.Backwards == 0)
                    slot.State.SampleOffset += sampleDelta;
                else
                    slot.State.SampleOffset -= sampleDelta;

                if (slot.State.Backwards == 0)
                {
                    if (slot.State.SampleOffset >= slot.Regs.Lea)
                    {
                        slot.State.SampleOffset = slot.Regs.Lea;
                        slot.State.Backwards = 1;
                    }
                }
                else
                {
                    if (slot.State.SampleOffset <= slot.Regs.Lsa)
                    {
                        slot.State.SampleOffset = slot.Regs.Lsa;
                        slot.State.Backwards = 0;
                    }
                }
            }

            if (slot.Regs.Pcm8b == 0)
                slot.State.AddressPointer = (uint)(slot.Regs.Sa + (slot.State.SampleOffset + mdOut) * 2);
            else
                slot.State.AddressPointer = (uint)(slot.Regs.Sa + (slot.State.SampleOffset + mdOut));
        }
    }

    private void ReadPipelineSample(Slot slot)
    {
        unchecked
        {
            uint address = slot.State.AddressPointer & 0xFFFFF;

            if (slot.State.Attenuation > PipelineInactiveAttenuation)
                return;

            if (slot.Regs.Pcm8b == 0)
            {
                address &= ~1u;
                slot.State.Wave = address < _soundRam.Length ? ReadWordWordSwapped(_soundRam, address) : (ushort)0;
            }
            else
                slot.State.Wave = address < _soundRam.Length ? (ushort)(ReadByteWordSwapped(_soundRam, address) << 8) : (ushort)0;

            slot.State.Output = (short)slot.State.Wave;
        }
    }

    private void AdvancePipelineEnvelope(Slot slot)
    {
        unchecked
        {
            int sampleMod4 = (int)(slot.State.EnvelopeStepsTaken & PipelineEnvelopeStepPhaseMask);

            if (slot.State.Attenuation >= PipelineInactiveAttenuation)
                return;

            if (slot.State.Envelope == EnvelopeState.Attack)
            {
                int rate = GetRate(slot, slot.Regs.Ar);
                int needStep = NeedEnvelopeStep(rate, slot.State.SampleCounter, slot);

                if (needStep != 0)
                {
                    int attackRate = 0;

                    if (rate <= PipelineFastEnvelopeRate)
                        attackRate = AttackRateTable[0, sampleMod4];
                    else
                        attackRate = AttackRateTable[rate - PipelineFastEnvelopeRate, sampleMod4];

                    int attenuation = slot.State.Attenuation;
                    int decrement = (attenuation >> attackRate) + 1;
                    slot.State.Attenuation = (ushort)Math.Max(0, attenuation - decrement);

                    if (slot.State.Attenuation == 0)
                        ChangeEnvelopeState(slot, EnvelopeState.Decay1);
                }
            }
            else if (slot.State.Envelope == EnvelopeState.Decay1)
            {
                DoDecay(slot,slot.Regs.D1r);

                if ((slot.State.Attenuation >> 5) >= slot.Regs.Dl)
                    ChangeEnvelopeState(slot, EnvelopeState.Decay2);
            }
            else if (slot.State.Envelope == EnvelopeState.Decay2)
                DoDecay(slot, slot.Regs.D2r);
            else if (slot.State.Envelope == EnvelopeState.Release)
                DoDecay(slot, slot.Regs.Rr);
        }
    }

    private void ApplyPipelineVolume(Slot slot)
    {
        unchecked
        {
            if (slot.State.Attenuation > PipelineInactiveAttenuation)
            {
                slot.State.Output = 0;
                return;
            }
            else
            {
                int alfoVal = 0;
                int lfoAdd = 0;
                short sample = 0;

                if (slot.Regs.Alfows == 0)
                    alfoVal = _alfoSawTable[slot.State.LfoPos];
                else if (slot.Regs.Alfows == 1)
                    alfoVal = _alfoSquareTable[slot.State.LfoPos];
                else if (slot.Regs.Alfows == 2)
                    alfoVal = _alfoTriTable[slot.State.LfoPos];
                else if (slot.Regs.Alfows == 3)
                    alfoVal = _alfoNoiseTable[slot.State.LfoPos];

                lfoAdd = slot.Regs.Alfos == 0
                    ? 0
                    : ((alfoVal + 1) >> (7 - slot.Regs.Alfos)) << 1;

                sample = ApplyVolume((ushort)slot.Regs.Tl, (ushort)(slot.State.Attenuation + lfoAdd), slot.State.Output);
                slot.State.Output = sample;
            }
        }
    }

    private void CommitPipelineSlot(Slot slot)
    {
        unchecked
        {
            uint previous = _soundStack[slot.State.Num + SoundSlotCount];
            _soundStack[slot.State.Num + SoundSlotCount] = (ushort)slot.State.Output;
            _soundStack[slot.State.Num] = (ushort)previous;

            slot.State.SampleCounter++;
            slot.State.LfoCounter++;
        }
    }

}
