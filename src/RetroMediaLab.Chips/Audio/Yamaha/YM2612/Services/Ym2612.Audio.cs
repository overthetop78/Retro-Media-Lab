
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    public void Update(Span<int> stereo, int samples)
    {
        if (samples < 0 || samples > stereo.Length / OutputChannelCount) throw new ArgumentOutOfRangeException(nameof(samples));
        unchecked
        {
            int i = default;
            int leftOutput = default;
            int rightOutput = default;
            refresh_fc_eg_chan(_state.CH[(int)(0)]);
            refresh_fc_eg_chan(_state.CH[(int)(1)]);
            if ((!((_state.OPN.Control.mode & SpecialChannelModeMask) != 0)))
            {
                refresh_fc_eg_chan(_state.CH[SpecialChannelIndex]);
            }
            else
            {
                if ((_state.CH[SpecialChannelIndex].Operators[(int)(0)].Incr == (-1)))
                {
                    refresh_fc_eg_slot(_state.CH[SpecialChannelIndex].Operators[(int)(0)], _state.OPN.SL3.fc[(int)(1)], unchecked((uint)(_state.OPN.SL3.kcode[(int)(1)])));
                    refresh_fc_eg_slot(_state.CH[SpecialChannelIndex].Operators[(int)(2)], _state.OPN.SL3.fc[(int)(2)], unchecked((uint)(_state.OPN.SL3.kcode[(int)(2)])));
                    refresh_fc_eg_slot(_state.CH[SpecialChannelIndex].Operators[(int)(1)], _state.OPN.SL3.fc[(int)(0)], unchecked((uint)(_state.OPN.SL3.kcode[(int)(0)])));
                    refresh_fc_eg_slot(_state.CH[SpecialChannelIndex].Operators[(int)(3)], _state.CH[SpecialChannelIndex].fc, unchecked((uint)(_state.CH[SpecialChannelIndex].kcode)));
                }
            }
            refresh_fc_eg_chan(_state.CH[(int)(3)]);
            refresh_fc_eg_chan(_state.CH[(int)(4)]);
            refresh_fc_eg_chan(_state.CH[(int)(5)]);
            for (i = 0; (i < samples); i++)
            {
                ChannelOutputs[(int)(0)] = 0;
                ChannelOutputs[(int)(1)] = 0;
                ChannelOutputs[(int)(2)] = 0;
                ChannelOutputs[(int)(3)] = 0;
                ChannelOutputs[(int)(4)] = 0;
                ChannelOutputs[(int)(5)] = 0;
                update_ssg_eg_channels(_state.CH);
                if ((!(_state.dacen != 0)))
                {
                    chan_calc(_state.CH, ChannelCount);
                }
                else
                {
                    ChannelOutputs[DacChannelIndex] = _state.dacout;
                    chan_calc(_state.CH, ChannelCount - 1);
                }
                advance_lfo();
                _state.OPN.eg_timer++;
                if ((_state.OPN.eg_timer >= EnvelopeTickSamples))
                {
                    _state.OPN.eg_timer = unchecked((uint)(0));
                    _state.OPN.eg_cnt++;
                    if ((_state.OPN.eg_cnt == EnvelopeCounterPeriod)) _state.OPN.eg_cnt = unchecked((uint)(1));
                    advance_eg_channels(_state.CH, _state.OPN.eg_cnt);
                }
                leftOutput = rightOutput = 0;
                for (int channel = 0; channel < ChannelCount; channel++)
                {
                    int value = Math.Clamp(ChannelOutputs[channel], FmOutputMinimum, FmOutputMaximum);
                    int left = (int)((uint)value & _state.OPN.pan[channel * OutputChannelCount]);
                    int right = (int)((uint)value & _state.OPN.pan[channel * OutputChannelCount + 1]);
                    if (chip_type == Discrete)
                    {
                        if (value < 0)
                        {
                            left -= (int)((DiscreteDacBiasBase - (_state.OPN.pan[channel * OutputChannelCount] & 1u)) << DiscreteDacBiasShift);
                            right -= (int)((DiscreteDacBiasBase - (_state.OPN.pan[channel * OutputChannelCount + 1] & 1u)) << DiscreteDacBiasShift);
                        }
                        else
                        {
                            left += (int)(DiscreteDacBiasBase << DiscreteDacBiasShift);
                            right += (int)(DiscreteDacBiasBase << DiscreteDacBiasShift);
                        }
                    }
                    leftOutput += left * _channelVolumes[channel] / ChannelVolumeUnit;
                    rightOutput += right * _channelVolumes[channel] / ChannelVolumeUnit;
                }
                stereo[i * OutputChannelCount] = leftOutput;
                stereo[i * OutputChannelCount + 1] = rightOutput;
                _state.OPN.SL3.key_csm <<= 1;
                AdvanceTimerA();
                if (((unchecked((int)(_state.OPN.SL3.key_csm)) & CsmKeyOffMask) != 0))
                {
                    KeyOffCsm(_state.CH[SpecialChannelIndex], 0);
                    KeyOffCsm(_state.CH[SpecialChannelIndex], 2);
                    KeyOffCsm(_state.CH[SpecialChannelIndex], 1);
                    KeyOffCsm(_state.CH[SpecialChannelIndex], 3);
                    _state.OPN.SL3.key_csm = unchecked((byte)(0));
                }
            }
            AdvanceTimerB(samples);
        }
    }
}
