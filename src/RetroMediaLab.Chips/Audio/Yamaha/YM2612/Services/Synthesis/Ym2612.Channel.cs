
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void chan_calc(ChannelState[] channels, int num)
    {
        unchecked
        {
            for (int channelIndex = 0; channelIndex < num; channelIndex++)
            {
                ChannelState CH = channels[channelIndex];
                OperatorState slot1 = CH.Operators[0];
                OperatorState slot2 = CH.Operators[2];
                OperatorState slot3 = CH.Operators[1];
                OperatorState slot4 = CH.Operators[3];
                int output = 0;
                uint AM = (_state.OPN.LFO_AM >> unchecked((int)(CH.ams)));
                uint eg_out = (slot1.vol_out + (AM & slot1.AMmask));
                int maskIndex = CH.ALGO << 2;
                Modulator2Input = (Carrier1Input = (Carrier2Input = (MemoryInput = 0)));
                _signals[CH.mem_connectIndex] = CH.mem_value;
                if ((eg_out < SilentEnvelopeThreshold))
                {
                    if ((unchecked((int)(CH.FB)) < DisabledFeedbackShift)) output = ((CH.FeedbackHistory[(int)(0)] + CH.FeedbackHistory[(int)(1)]) >> unchecked((int)(CH.FB)));
                    output = op_calc1(slot1.phase, eg_out, unchecked((uint)(output)), op_mask[maskIndex + 0]);
                }
                CH.FeedbackHistory[(int)(0)] = CH.FeedbackHistory[(int)(1)];
                CH.FeedbackHistory[(int)(1)] = output;
                if (CH.connect1Index < 0)
                {
                    MemoryInput = (Carrier1Input = (Carrier2Input = output));
                }
                else
                {
                    _signals[CH.connect1Index] = output;
                }
                eg_out = (slot3.vol_out + (AM & slot3.AMmask));
                if ((eg_out < SilentEnvelopeThreshold)) _signals[CH.connect3Index] += op_calc(slot3.phase, eg_out, unchecked((uint)(Modulator2Input)), op_mask[maskIndex + 2]);
                eg_out = (slot2.vol_out + (AM & slot2.AMmask));
                if ((eg_out < SilentEnvelopeThreshold)) _signals[CH.connect2Index] += op_calc(slot2.phase, eg_out, unchecked((uint)(Carrier1Input)), op_mask[maskIndex + 1]);
                eg_out = (slot4.vol_out + (AM & slot4.AMmask));
                if ((eg_out < SilentEnvelopeThreshold)) _signals[CH.connect4Index] += op_calc(slot4.phase, eg_out, unchecked((uint)(Carrier2Input)), op_mask[maskIndex + 3]);
                CH.mem_value = MemoryInput;
                if ((CH.pms != 0))
                {
                    if ((((_state.OPN.Control.mode & SpecialChannelModeMask) != 0) && (channelIndex == SpecialChannelIndex)))
                    {
                        byte kc = _state.CH[SpecialChannelIndex].kcode;
                        uint pm = (unchecked((uint)(_state.CH[SpecialChannelIndex].pms)) + _state.OPN.LFO_PM);
                        update_phase_lfo_slot(slot1, pm, kc, _state.OPN.SL3.block_fnum[(int)(1)]);
                        update_phase_lfo_slot(slot2, pm, kc, _state.OPN.SL3.block_fnum[(int)(2)]);
                        update_phase_lfo_slot(slot3, pm, kc, _state.OPN.SL3.block_fnum[(int)(0)]);
                        update_phase_lfo_slot(slot4, pm, kc, _state.CH[SpecialChannelIndex].block_fnum);
                    }
                    else
                    {
                        update_phase_lfo_channel(CH);
                    }
                }
                else
                {
                    slot1.phase += unchecked((uint)(slot1.Incr));
                    slot2.phase += unchecked((uint)(slot2.Incr));
                    slot3.phase += unchecked((uint)(slot3.Incr));
                    slot4.phase += unchecked((uint)(slot4.Incr));
                }
            }
        }
    }
}
