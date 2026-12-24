
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_ChGenerate(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + ChannelAccumulateDelay) % OperatorCount);
            uint channel = chip.channel;
            uint op = (slot / ChannelCount);
            uint test_dac = unchecked((uint)(chip.mode_test_2c[DacBypassTestBit]));
            short acc = chip.ch_acc[(int)(channel)];
            short add = unchecked((short)(test_dac));
            short sum = unchecked((short)(0));
            if (((op == unchecked((uint)(0))) && (!(test_dac != 0))))
            {
                acc = unchecked((short)(0));
            }
            if (((AlgorithmRoutingTable[(int)((((op * RoutingOperatorStride) + RoutingCarrierOutputOffset) + unchecked((uint)(chip.connect[(int)(channel)]))))] != 0) && (!(test_dac != 0))))
            {
                add += unchecked((short)((unchecked((int)(chip.fm_out[(int)(slot)])) >> ChannelOperatorShift)));
            }
            sum = unchecked((short)((unchecked((int)(acc)) + unchecked((int)(add)))));
            if ((unchecked((int)(sum)) > ChannelAccumulatorMaximum))
            {
                sum = unchecked((short)(ChannelAccumulatorMaximum));
            }
            else if ((unchecked((int)(sum)) < ChannelAccumulatorMinimum))
            {
                sum = unchecked((short)(ChannelAccumulatorMinimum));
            }
            if (((op == unchecked((uint)(0))) || (test_dac != 0)))
            {
                chip.ch_out[(int)(channel)] = chip.ch_acc[(int)(channel)];
            }
            chip.ch_acc[(int)(channel)] = sum;
        }
    }
}
