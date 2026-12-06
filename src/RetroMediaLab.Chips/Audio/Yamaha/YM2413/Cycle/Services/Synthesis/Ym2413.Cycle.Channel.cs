using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
public sealed partial class Cycle
{
    private void OPLL_Channel(State chip)
    {
        unchecked
        {
            short sign = default;
            short ch_out = chip.ch_out;
            byte ismod = unchecked((byte)(((chip.cycles / unchecked((uint)(3))) & unchecked((uint)(1)))));
            byte mute_m = (((ismod != 0) || (((unchecked((int)(chip.rm_enable)) & 64) != 0) && (((chip.cycles + unchecked((uint)(15))) % unchecked((uint)(18))) >= unchecked((uint)(12))))) ? (byte)1 : (byte)0);
            byte mute_r = unchecked((byte)(1));
            if ((chip.chip_type == unchecked((uint)(1)))) {
            chip.output_m = ch_out;
            if ((unchecked((int)(chip.output_m)) >= 0)) {
            chip.output_m++;
            }
            if ((mute_m != 0)) {
            chip.output_m = unchecked((short)(0));
            }
            chip.output_r = unchecked((short)(0));
            return;
            } else {
            if (((unchecked((int)(chip.rm_enable)) & 64) != 0)) {
            switch (chip.cycles) {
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
            mute_r = unchecked((byte)(0));
            break;
            }
            }
            if ((chip.chip_type == unchecked((uint)(2)))) {
            if ((mute_m != 0)) chip.output_m = unchecked((short)(0)); else chip.output_m = ch_out;
            if ((mute_r != 0)) chip.output_r = unchecked((short)(0)); else chip.output_r = ch_out;
            } else {
            sign = unchecked((short)((unchecked((int)(ch_out)) >> 8)));
            if ((unchecked((int)(ch_out)) >= 0)) {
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
