
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void UpdateDacOutputs(State chip)
        {
            unchecked
            {
                short sign = default;
                short ch_out = chip.ch_out;
                byte ismod = unchecked((byte)(((chip.cycles / 3u) & 1u)));
                byte mute_m = (((ismod != 0) || (((unchecked((int)(chip.rm_enable)) & DelayedRhythmEnableMask) != 0) && (((chip.cycles + 15u) % OperatorPhaseCount) >= 12u))) ? (byte)1 : (byte)0);
                byte mute_r = 1;
                if ((chip.chip_type == Ds1001))
                {
                    chip.output_m = ch_out;
                    if ((unchecked((int)(chip.output_m)) >= 0))
                    {
                        chip.output_m++;
                    }
                    if ((mute_m != 0))
                    {
                        chip.output_m = unchecked((short)(0));
                    }
                    chip.output_r = unchecked((short)(0));
                    return;
                }
                else
                {
                    if (((unchecked((int)(chip.rm_enable)) & DelayedRhythmEnableMask) != 0))
                    {
                        switch (chip.cycles)
                        {
                            case 16:
                            case 17:
                            case 0:
                            case 1:
                            case 2:
                            case 3:
                            case 4:
                            case 5:
                            case 9:
                            case 10:
                                mute_r = 0;
                                break;
                        }
                    }
                    if ((chip.chip_type == Ym2413B))
                    {
                        if ((mute_m != 0)) chip.output_m = unchecked((short)(0)); else chip.output_m = ch_out;
                        if ((mute_r != 0)) chip.output_r = unchecked((short)(0)); else chip.output_r = ch_out;
                    }
                    else
                    {
                        sign = unchecked((short)((unchecked((int)(ch_out)) >> 8)));
                        if ((unchecked((int)(ch_out)) >= 0))
                        {
                            ch_out++;
                            sign++;
                        }
                        if ((mute_m != 0)) chip.output_m = sign; else chip.output_m = ch_out;
                        if ((mute_r != 0)) chip.output_r = sign; else chip.output_r = ch_out;
                    }
                }
            }
        }
    }
}
