
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void WriteRegister(int r, int v)
        {
            unchecked
            {
                ChannelState channelState;
                OperatorState operatorState;
                r &= RegisterValueMask;
                v &= RegisterValueMask;
                switch ((r & RegisterGroupMask))
                {
                    case 0:
                        {
                            switch ((r & RegisterIndexMask))
                            {
                                case 0:
                                case 1:
                                case 2:
                                case 3:
                                case 4:
                                case 5:
                                case 6:
                                case 7:
                                    {
                                        _state.inst_tab[((int)(r))] = unchecked((byte)(v));
                                        UpdateUserInstrument(unchecked((byte)(r)));
                                        break;
                                    }
                                case RhythmControlRegister:
                                    {
                                        if (((v & RhythmModeMask) != 0))
                                        {
                                            if (((unchecked((int)(_state.rhythm)) & RhythmModeMask) == 0))
                                            {
                                                LoadInstrument(6u, (_state.inst_tab.AsSpan(RhythmInstrumentStart * InstrumentBytes)));
                                                LoadInstrument(7u, (_state.inst_tab.AsSpan((RhythmInstrumentStart + 1) * InstrumentBytes)));
                                                channelState = _state.Channels[7];
                                                operatorState = channelState.Operators[0];
                                                operatorState.TL = unchecked((uint)((((unchecked((int)(_state.instvol_r[7])) >> 4) << 2) << ((10 - 2) - 7))));
                                                operatorState.TLL = unchecked((int)((operatorState.TL + (channelState.ksl_base >> unchecked((int)(operatorState.ksl))))));
                                                LoadInstrument(8u, (_state.inst_tab.AsSpan((RhythmInstrumentStart + 2) * InstrumentBytes)));
                                                channelState = _state.Channels[8];
                                                operatorState = channelState.Operators[0];
                                                operatorState.TL = unchecked((uint)((((unchecked((int)(_state.instvol_r[8])) >> 4) << 2) << ((10 - 2) - 7))));
                                                operatorState.TLL = unchecked((int)((operatorState.TL + (channelState.ksl_base >> unchecked((int)(operatorState.ksl))))));
                                            }
                                            if (((v & 16) != 0))
                                            {
                                                SetKey(_state.Channels[6].Operators[0], RhythmKeySource);
                                                SetKey(_state.Channels[6].Operators[1], RhythmKeySource);
                                            }
                                            else
                                            {
                                                ClearKey(_state.Channels[6].Operators[0], ~RhythmKeySource);
                                                ClearKey(_state.Channels[6].Operators[1], ~RhythmKeySource);
                                            }
                                            if (((v & 1) != 0)) SetKey(_state.Channels[7].Operators[0], RhythmKeySource); else ClearKey(_state.Channels[7].Operators[0], ~RhythmKeySource);
                                            if (((v & 8) != 0)) SetKey(_state.Channels[7].Operators[1], RhythmKeySource); else ClearKey(_state.Channels[7].Operators[1], ~RhythmKeySource);
                                            if (((v & 4) != 0)) SetKey(_state.Channels[8].Operators[0], RhythmKeySource); else ClearKey(_state.Channels[8].Operators[0], ~RhythmKeySource);
                                            if (((v & 2) != 0)) SetKey(_state.Channels[8].Operators[1], RhythmKeySource); else ClearKey(_state.Channels[8].Operators[1], ~RhythmKeySource);
                                        }
                                        else
                                        {
                                            if (((unchecked((int)(_state.rhythm)) & RhythmModeMask) != 0))
                                            {
                                                LoadInstrument(6u, (_state.inst_tab.AsSpan((int)((unchecked((int)(_state.instvol_r[6])) >> 4)) * InstrumentBytes)));
                                                LoadInstrument(7u, (_state.inst_tab.AsSpan((int)((unchecked((int)(_state.instvol_r[7])) >> 4)) * InstrumentBytes)));
                                                LoadInstrument(8u, (_state.inst_tab.AsSpan((int)((unchecked((int)(_state.instvol_r[8])) >> 4)) * InstrumentBytes)));
                                            }
                                            ClearKey(_state.Channels[6].Operators[0], ~RhythmKeySource);
                                            ClearKey(_state.Channels[6].Operators[1], ~RhythmKeySource);
                                            ClearKey(_state.Channels[7].Operators[0], ~RhythmKeySource);
                                            ClearKey(_state.Channels[7].Operators[1], ~RhythmKeySource);
                                            ClearKey(_state.Channels[8].Operators[0], ~RhythmKeySource);
                                            ClearKey(_state.Channels[8].Operators[1], ~RhythmKeySource);
                                        }
                                        _state.rhythm = unchecked((byte)((v & RhythmControlMask)));
                                        break;
                                    }
                            }
                            break;
                        }
                    case FirstChannelRegister:
                    case FrequencyHighRegisterGroup:
                        {
                            int block_fnum = default;
                            int chan = (r & RegisterIndexMask);
                            if ((chan >= SampleChannelCount)) chan -= SampleChannelCount;
                            channelState = _state.Channels[(int)(chan)];
                            byte previousSustain = channelState.sus;
                            if (((r & 16) != 0))
                            {
                                block_fnum = unchecked((int)(((channelState.block_fnum & 3840u) | unchecked((uint)(v)))));
                            }
                            else
                            {
                                block_fnum = unchecked((int)((unchecked((uint)(((v & RegisterIndexMask) << 8))) | (channelState.block_fnum & 255u))));
                                if (((v & 16) != 0))
                                {
                                    SetKey(channelState.Operators[0], MelodyKeySource);
                                    SetKey(channelState.Operators[1], MelodyKeySource);
                                }
                                else
                                {
                                    ClearKey(channelState.Operators[0], ~MelodyKeySource);
                                    ClearKey(channelState.Operators[1], ~MelodyKeySource);
                                }
                                channelState.sus = unchecked((byte)((v & SustainControlMask)));
                            }
                            if ((channelState.block_fnum != unchecked((uint)(block_fnum))))
                            {
                                byte block = default;
                                channelState.block_fnum = unchecked((uint)(block_fnum));
                                channelState.kcode = unchecked((byte)(((block_fnum & 3840) >> 8)));
                                channelState.ksl_base = KeyScaleLevelTable[(int)((block_fnum >> 5))];
                                block_fnum = (block_fnum * 2);
                                block = unchecked((byte)(((block_fnum & 7168) >> 10)));
                                channelState.fc = (((uint)(block_fnum & 1023) << 12) >> (7 - unchecked((int)(block))));
                                channelState.Operators[0].TLL = unchecked((int)((channelState.Operators[0].TL + (channelState.ksl_base >> unchecked((int)(channelState.Operators[0].ksl))))));
                                channelState.Operators[1].TLL = unchecked((int)((channelState.Operators[1].TL + (channelState.ksl_base >> unchecked((int)(channelState.Operators[1].ksl))))));
                                UpdateOperatorFrequency(channelState, channelState.Operators[0]);
                                UpdateOperatorFrequency(channelState, channelState.Operators[1]);
                            }
                            else if (channelState.sus != previousSustain)
                            {
                                UpdateSustainReleaseRate(channelState, channelState.Operators[0]);
                                UpdateSustainReleaseRate(channelState, channelState.Operators[1]);
                            }
                            break;
                        }
                    case InstrumentVolumeRegisterGroup:
                        {
                            int chan = (r & RegisterIndexMask);
                            if ((chan >= SampleChannelCount)) chan -= SampleChannelCount;
                            channelState = _state.Channels[(int)(chan)];
                            operatorState = channelState.Operators[1];
                            operatorState.TL = unchecked((uint)((((v & RegisterIndexMask) << 2) << ((10 - 2) - 7))));
                            operatorState.TLL = unchecked((int)((operatorState.TL + (channelState.ksl_base >> unchecked((int)(operatorState.ksl))))));
                            if (((chan >= BassDrumChannel) && ((unchecked((int)(_state.rhythm)) & RhythmModeMask) != 0)))
                            {
                                if ((chan >= HiHatSnareChannel))
                                {
                                    operatorState = channelState.Operators[0];
                                    operatorState.TL = unchecked((uint)((((v >> 4) << 2) << ((10 - 2) - 7))));
                                    operatorState.TLL = unchecked((int)((operatorState.TL + (channelState.ksl_base >> unchecked((int)(operatorState.ksl))))));
                                }
                            }
                            else
                            {
                                if (((unchecked((int)(_state.instvol_r[(int)(chan)])) & RegisterGroupMask) != (v & RegisterGroupMask)))
                                {
                                    _state.instvol_r[(int)(chan)] = unchecked((byte)(v));
                                    LoadInstrument(unchecked((uint)(chan)), (_state.inst_tab.AsSpan((int)((v >> 4)) * InstrumentBytes)));
                                }
                            }
                            break;
                        }
                    default:
                        break;
                }
            }
        }
        private void WritePort(uint a, uint v)
        {
            if ((a & 1u) == 0)
                _state.address = (byte)v;
            else
                WriteRegister(_state.address, (byte)v);
        }

    }
}
