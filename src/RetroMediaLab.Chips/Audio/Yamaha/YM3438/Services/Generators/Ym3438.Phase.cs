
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
            uint fnum_h = (fnum >> 4);
            uint fm = default;
            uint basefreq = default;
            byte lfo = chip.lfo_pm;
            byte lfo_l = unchecked((byte)((unchecked((int)(lfo)) & 15)));
            byte pms = chip.pms[(int)(chan)];
            byte dt = chip.dt[(int)(slot)];
            byte dt_l = unchecked((byte)((unchecked((int)(dt)) & 3)));
            byte detune = unchecked((byte)(0));
            byte block = default;
            byte note = default;
            byte sum = default;
            byte sum_h = default;
            byte sum_l = default;
            byte kcode = chip.pg_kcode;
            fnum <<= 1;
            if (((unchecked((int)(lfo_l)) & 8) != 0))
            {
                lfo_l ^= unchecked((byte)(15));
            }
            int index = ((int)pms << 3) + (int)lfo_l;
            fm = (fnum_h >> (int)pg_lfo_sh1[index]) + (fnum_h >> (int)pg_lfo_sh2[index]);
            if ((unchecked((int)(pms)) > 5))
            {
                fm <<= (unchecked((int)(pms)) - 5);
            }
            fm >>= 2;
            if (((unchecked((int)(lfo)) & 16) != 0))
            {
                fnum -= fm;
            }
            else
            {
                fnum += fm;
            }
            fnum &= unchecked((uint)(4095));
            basefreq = ((fnum << unchecked((int)(chip.pg_block))) >> 2);
            if ((dt_l != 0))
            {
                if ((unchecked((int)(kcode)) > 28))
                {
                    kcode = unchecked((byte)(28));
                }
                block = unchecked((byte)((unchecked((int)(kcode)) >> 2)));
                note = unchecked((byte)((unchecked((int)(kcode)) & 3)));
                sum = unchecked((byte)(((unchecked((int)(block)) + 9) + (((unchecked((int)(dt_l)) == 3) ? (int)1 : (int)0) | (unchecked((int)(dt_l)) & 2)))));
                sum_h = unchecked((byte)((unchecked((int)(sum)) >> 1)));
                sum_l = unchecked((byte)((unchecked((int)(sum)) & 1)));
                detune = unchecked((byte)((pg_detune[(int)(((unchecked((int)(sum_l)) << 2) | unchecked((int)(note))))] >> (9 - unchecked((int)(sum_h))))));
            }
            if (((unchecked((int)(dt)) & 4) != 0))
            {
                basefreq -= unchecked((uint)(detune));
            }
            else
            {
                basefreq += unchecked((uint)(detune));
            }
            basefreq &= unchecked((uint)(131071));
            chip.pg_inc[(int)(slot)] = ((basefreq * unchecked((uint)(chip.multi[(int)(slot)]))) >> 1);
            chip.pg_inc[(int)(slot)] &= unchecked((uint)(1048575));
        }
    }

    private void OPN2_PhaseGenerate(State chip)
    {
        unchecked
        {
            uint slot = default;
            slot = ((chip.cycles + unchecked((uint)(20))) % unchecked((uint)(24)));
            if ((chip.pg_reset[(int)(slot)] != 0))
            {
                chip.pg_inc[(int)(slot)] = unchecked((uint)(0));
            }
            slot = ((chip.cycles + unchecked((uint)(19))) % unchecked((uint)(24)));
            if (((chip.pg_reset[(int)(slot)] != 0) || (chip.mode_test_21[(int)(3)] != 0)))
            {
                chip.pg_phase[(int)(slot)] = unchecked((uint)(0));
            }
            chip.pg_phase[(int)(slot)] += chip.pg_inc[(int)(slot)];
            chip.pg_phase[(int)(slot)] &= unchecked((uint)(1048575));
        }
    }
}
