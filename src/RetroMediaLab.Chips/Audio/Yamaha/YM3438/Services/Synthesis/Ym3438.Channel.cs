
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_ChGenerate(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + unchecked((uint)(18))) % unchecked((uint)(24)));
            uint channel = chip.channel;
            uint op = (slot / unchecked((uint)(6)));
            uint test_dac = unchecked((uint)(chip.mode_test_2c[(int)(5)]));
            short acc = chip.ch_acc[(int)(channel)];
            short add = unchecked((short)(test_dac));
            short sum = unchecked((short)(0));
            if (((op == unchecked((uint)(0))) && (!(test_dac != 0))))
            {
                acc = unchecked((short)(0));
            }
            if (((fm_algorithm[(int)((((op * unchecked((uint)(48))) + unchecked((uint)((5 * 8)))) + unchecked((uint)(chip.connect[(int)(channel)]))))] != 0) && (!(test_dac != 0))))
            {
                add += unchecked((short)((unchecked((int)(chip.fm_out[(int)(slot)])) >> 5)));
            }
            sum = unchecked((short)((unchecked((int)(acc)) + unchecked((int)(add)))));
            if ((unchecked((int)(sum)) > 255))
            {
                sum = unchecked((short)(255));
            }
            else if ((unchecked((int)(sum)) < (-256)))
            {
                sum = unchecked((short)((-256)));
            }
            if (((op == unchecked((uint)(0))) || (test_dac != 0)))
            {
                chip.ch_out[(int)(channel)] = chip.ch_acc[(int)(channel)];
            }
            chip.ch_acc[(int)(channel)] = sum;
        }
    }
}
