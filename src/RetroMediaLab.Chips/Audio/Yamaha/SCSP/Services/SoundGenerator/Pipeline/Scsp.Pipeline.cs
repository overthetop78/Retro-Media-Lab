using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private enum EnvelopeState { Attack, Decay1, Decay2, Release }

    private readonly Slot[] _slots = new Slot[32];
    private readonly ushort[] _soundStack = new ushort[64];

    private void Op1(Slot slot)
    {
        unchecked
        {
            int oct = slot.Regs.Oct ^ 8;
            uint fns = (uint)(slot.Regs.Fns ^ 0x400);
            uint phaseIncrement = fns << oct;
            int plfoVal = 0;
            int plfoShifted = 0;

            if (slot.State.Attenuation > 0x3bf)
                return;

            if (slot.State.LfoCounter % LfoStepTable[slot.Regs.Lfof] == 0)
            {
                slot.State.LfoCounter = 0;
                slot.State.LfoPos++;

                if (slot.State.LfoPos > 0xff)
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

            slot.State.WaveformPhaseValue &= (1 << 18) - 1;
            slot.State.WaveformPhaseValue += (int)(phaseIncrement + (uint)plfoShifted);
        }
    }

    private void Op2(Slot slot)
    {
        unchecked
        {
            int mdOut = 0;
            int sampleDelta = slot.State.WaveformPhaseValue >> 18;

            if (slot.State.Attenuation > 0x3bf)
                return;

            if (slot.Regs.Mdl != 0)
            {

                int xSel = GetSlot(slot, slot.Regs.Mdxsl);
                int ySel = GetSlot(slot, slot.Regs.Mdysl);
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
                    slot.State.Attenuation = 0x3ff;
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

    private void Op3(Slot slot)
    {
        unchecked
        {
            uint addr = (slot.State.AddressPointer) & 0x7FFFF;

            if (slot.State.Attenuation > 0x3bf)
                return;

            if (slot.Regs.Pcm8b == 0)
                slot.State.Wave = (ushort)SoundCpuReadWord(addr & ~1u);
            else
                slot.State.Wave = (ushort)(SoundCpuReadByte(addr) << 8);

            slot.State.Output = (short)slot.State.Wave;
        }
    }

    private void Op4(Slot slot)
    {
        unchecked
        {
            int sampleMod4 = (int)(slot.State.EnvelopeStepsTaken & 3);

            if (slot.State.Attenuation >= 0x3bf)
                return;

            if (slot.State.Envelope == EnvelopeState.Attack)
            {
                int rate = GetRate(slot, slot.Regs.Ar);
                int needStep = NeedEnvelopeStep(rate, slot.State.SampleCounter, slot);

                if (needStep != 0)
                {
                    int attackRate = 0;

                    if (rate <= 0x30)
                        attackRate = AttackRateTable[0, sampleMod4];
                    else
                        attackRate = AttackRateTable[rate - 0x30, sampleMod4];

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

    private void Op5(Slot slot)
    {
        unchecked
        {
            if (slot.State.Attenuation > 0x3bf)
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

    private void Op6(Slot slot)
    {
        unchecked
        {

        }
    }

    private void Op7(Slot slot)
    {
        unchecked
        {
            uint previous = _soundStack[slot.State.Num + 32];
            _soundStack[slot.State.Num + 32] = (ushort)slot.State.Output;
            _soundStack[slot.State.Num] = (ushort)previous;

            slot.State.SampleCounter++;
            slot.State.LfoCounter++;
        }
    }

}
