
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_PhaseCalcIncrement(State chip)
    {
        unchecked
        {
            uint chan = chip.channel;
            uint slot = chip.cycles;
            uint fnum = unchecked((uint)(chip.pg_fnum));
            uint fnum_h = (fnum >> PhaseFrequencyHighShift);
            uint fm = default;
            uint basefreq = default;
            byte lfo = chip.lfo_pm;
            byte lfo_l = unchecked((byte)((unchecked((int)(lfo)) & PhaseModulationQuarterMask)));
            byte pms = chip.pms[(int)(chan)];
            byte dt = chip.dt[(int)(slot)];
            byte dt_l = unchecked((byte)((unchecked((int)(dt)) & DetuneMagnitudeMask)));
            byte detune = unchecked((byte)(0));
            byte block = default;
            byte note = default;
            byte sum = default;
            byte sum_h = default;
            byte sum_l = default;
            byte kcode = chip.pg_kcode;
            fnum <<= 1;
            if (((unchecked((int)(lfo_l)) & PhaseModulationMirrorMask) != 0))
            {
                lfo_l ^= unchecked((byte)(PhaseModulationQuarterMask));
            }
            int index = ((int)pms << PhaseModulationDepthShift) + (int)lfo_l;
            fm = (fnum_h >> (int)PhaseModulationShift1Table[index]) + (fnum_h >> (int)PhaseModulationShift2Table[index]);
            if ((unchecked((int)(pms)) > PhaseModulationDepthThreshold))
            {
                fm <<= (unchecked((int)(pms)) - PhaseModulationDepthThreshold);
            }
            fm >>= PhaseModulationScaleShift;
            if (((unchecked((int)(lfo)) & PhaseModulationSignMask) != 0))
            {
                fnum -= fm;
            }
            else
            {
                fnum += fm;
            }
            fnum &= PhaseFrequencyMask;
            basefreq = ((fnum << unchecked((int)(chip.pg_block))) >> PhaseModulationScaleShift);
            if ((dt_l != 0))
            {
                if ((unchecked((int)(kcode)) > DetuneKeyCodeMaximum))
                {
                    kcode = unchecked((byte)(DetuneKeyCodeMaximum));
                }
                block = unchecked((byte)((unchecked((int)(kcode)) >> DetuneNoteShift)));
                note = unchecked((byte)((unchecked((int)(kcode)) & DetuneNoteMask)));
                sum = unchecked((byte)(((unchecked((int)(block)) + DetuneBlockBias) + (((unchecked((int)(dt_l)) == DetuneMagnitudeMask) ? (int)1 : (int)0) | (unchecked((int)(dt_l)) & DetuneHighMagnitudeBit)))));
                sum_h = unchecked((byte)((unchecked((int)(sum)) >> 1)));
                sum_l = unchecked((byte)((unchecked((int)(sum)) & 1)));
                detune = unchecked((byte)((DetuneTable[(int)(((unchecked((int)(sum_l)) << DetuneNoteShift) | unchecked((int)(note))))] >> (DetuneBlockBias - unchecked((int)(sum_h))))));
            }
            if (((unchecked((int)(dt)) & DetuneSignMask) != 0))
            {
                basefreq -= unchecked((uint)(detune));
            }
            else
            {
                basefreq += unchecked((uint)(detune));
            }
            basefreq &= PhaseBaseFrequencyMask;
            chip.pg_inc[(int)(slot)] = ((basefreq * unchecked((uint)(chip.multi[(int)(slot)]))) >> 1);
            chip.pg_inc[(int)(slot)] &= PhaseAccumulatorMask;
        }
    }

    private void OPN2_PhaseGenerate(State chip)
    {
        unchecked
        {
            uint slot = default;
            slot = ((chip.cycles + PhaseIncrementResetDelay) % OperatorCount);
            if ((chip.pg_reset[(int)(slot)] != 0))
            {
                chip.pg_inc[(int)(slot)] = unchecked((uint)(0));
            }
            slot = ((chip.cycles + PhaseAdvanceDelay) % OperatorCount);
            if (((chip.pg_reset[(int)(slot)] != 0) || (chip.mode_test_21[PhaseResetTestBit] != 0)))
            {
                chip.pg_phase[(int)(slot)] = unchecked((uint)(0));
            }
            chip.pg_phase[(int)(slot)] += chip.pg_inc[(int)(slot)];
            chip.pg_phase[(int)(slot)] &= PhaseAccumulatorMask;
        }
    }
}
