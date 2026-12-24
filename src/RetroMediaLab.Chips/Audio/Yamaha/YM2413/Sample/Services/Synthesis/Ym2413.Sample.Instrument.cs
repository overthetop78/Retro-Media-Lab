
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void SetOperatorModeAndMultiplier(int slot, int v)
        {
            unchecked
            {
                ChannelState channelState = _state.Channels[(int)((slot / OperatorsPerChannel))];
                OperatorState operatorState = channelState.Operators[(int)((slot & (OperatorsPerChannel - 1)))];
                operatorState.mul = FrequencyMultiplierTable[(int)((v & InstrumentNibbleMask))];
                operatorState.KSR = unchecked((byte)((((v & KeyScaleRateModeMask) != 0) ? 0 : 2)));
                operatorState.eg_type = unchecked((byte)((v & EnvelopeTypeMask)));
                operatorState.vib = unchecked((byte)((v & VibratoModeMask)));
                operatorState.AMmask = unchecked((uint)((((v & AmplitudeModeMask) != 0) ? (~0) : 0)));
                UpdateOperatorFrequency(channelState, operatorState);
            }
        }
        private void SetModulatorLevel(int chan, int v)
        {
            unchecked
            {
                ChannelState channelState = _state.Channels[(int)(chan)];
                OperatorState operatorState = channelState.Operators[0];
                int ksl = (v >> KeyScaleLevelShift);
                operatorState.ksl = unchecked((byte)(((ksl != 0) ? (KeyScaleLevelMaximum - ksl) : DisabledKeyScaleShift)));
                operatorState.TL = unchecked((uint)(((v & ModulatorTotalLevelMask) << TotalLevelScaleShift)));
                operatorState.TLL = unchecked((int)((operatorState.TL + (channelState.ksl_base >> unchecked((int)(operatorState.ksl))))));
            }
        }
        private void SetWaveformsAndFeedback(int chan, int v)
        {
            unchecked
            {
                ChannelState channelState = _state.Channels[(int)(chan)];
                OperatorState operatorState = channelState.Operators[0];
                operatorState.wavetable = unchecked((uint)((((v & ModulatorWaveformMask) >> 3) * WaveformLength)));
                operatorState.fb_shift = unchecked((byte)((((v & FeedbackMask) != 0) ? ((v & FeedbackMask) + FeedbackShiftBase) : 0)));
                operatorState = channelState.Operators[1];
                operatorState.wavetable = unchecked((uint)((((v & CarrierWaveformMask) >> 4) * WaveformLength)));
                v >>= KeyScaleLevelShift;
                operatorState.ksl = unchecked((byte)(((v != 0) ? (KeyScaleLevelMaximum - v) : DisabledKeyScaleShift)));
                operatorState.TLL = unchecked((int)((operatorState.TL + (channelState.ksl_base >> unchecked((int)(operatorState.ksl))))));
            }
        }
        private void SetAttackDecayRates(int slot, int v)
        {
            unchecked
            {
                ChannelState channelState = _state.Channels[(int)((slot / OperatorsPerChannel))];
                OperatorState operatorState = channelState.Operators[(int)((slot & (OperatorsPerChannel - 1)))];
                operatorState.ar = unchecked((uint)((((v >> 4) != 0) ? (EnvelopeRateOffset + ((v >> 4) << EnvelopeRateShift)) : 0)));
                UpdateAttackRate(operatorState);
                operatorState.dr = unchecked((uint)((((v & InstrumentNibbleMask) != 0) ? (EnvelopeRateOffset + ((v & InstrumentNibbleMask) << EnvelopeRateShift)) : 0)));
                operatorState.eg_sh_dr = EnvelopeRateShiftTable[(int)((operatorState.dr + unchecked((uint)(operatorState.ksr))))];
                operatorState.eg_sel_dr = EnvelopeRateSelectTable[(int)((operatorState.dr + unchecked((uint)(operatorState.ksr))))];
            }
        }
        private void SetSustainReleaseRates(int slot, int v)
        {
            unchecked
            {
                ChannelState channelState = _state.Channels[(int)((slot / OperatorsPerChannel))];
                OperatorState operatorState = channelState.Operators[(int)((slot & (OperatorsPerChannel - 1)))];
                operatorState.sl = SustainLevelTable[(int)((v >> 4))];
                operatorState.rr = unchecked((uint)((((v & InstrumentNibbleMask) != 0) ? (EnvelopeRateOffset + ((v & InstrumentNibbleMask) << EnvelopeRateShift)) : 0)));
                operatorState.eg_sh_rr = EnvelopeRateShiftTable[(int)((operatorState.rr + unchecked((uint)(operatorState.ksr))))];
                operatorState.eg_sel_rr = EnvelopeRateSelectTable[(int)((operatorState.rr + unchecked((uint)(operatorState.ksr))))];
            }
        }
        private void LoadInstrument(uint channel, ReadOnlySpan<byte> instrument)
        {
            unchecked
            {
                uint slot = channel * OperatorsPerChannel;
                SetOperatorModeAndMultiplier(unchecked((int)(slot)), unchecked((int)(instrument[0])));
                SetOperatorModeAndMultiplier(unchecked((int)((slot + 1u))), unchecked((int)(instrument[1])));
                SetModulatorLevel(unchecked((int)(channel)), unchecked((int)(instrument[2])));
                SetWaveformsAndFeedback(unchecked((int)(channel)), unchecked((int)(instrument[3])));
                SetAttackDecayRates(unchecked((int)(slot)), unchecked((int)(instrument[4])));
                SetAttackDecayRates(unchecked((int)((slot + 1u))), unchecked((int)(instrument[5])));
                SetSustainReleaseRates(unchecked((int)(slot)), unchecked((int)(instrument[6])));
                SetSustainReleaseRates(unchecked((int)((slot + 1u))), unchecked((int)(instrument[7])));
            }
        }
        private void UpdateUserInstrument(byte r)
        {
            unchecked
            {
                ReadOnlySpan<byte> inst = (_state.inst_tab.AsSpan(0, InstrumentBytes));
                uint chan = default;
                uint channelCount = SampleChannelCount;
                if (((unchecked((int)(_state.rhythm)) & RhythmModeMask) != 0)) channelCount = BassDrumChannel;
                switch ((unchecked((int)(r)) & 7))
                {
                    case 0:
                        for (chan = 0u; (chan < channelCount); chan++)
                        {
                            if (((unchecked((int)(_state.instvol_r[(int)(chan)])) & RegisterGroupMask) == 0))
                            {
                                SetOperatorModeAndMultiplier(unchecked((int)((chan * OperatorsPerChannel))), unchecked((int)(inst[0])));
                            }
                        }
                        break;
                    case 1:
                        for (chan = 0u; (chan < channelCount); chan++)
                        {
                            if (((unchecked((int)(_state.instvol_r[(int)(chan)])) & RegisterGroupMask) == 0))
                            {
                                SetOperatorModeAndMultiplier(unchecked((int)(((chan * OperatorsPerChannel) + 1u))), unchecked((int)(inst[1])));
                            }
                        }
                        break;
                    case 2:
                        for (chan = 0u; (chan < channelCount); chan++)
                        {
                            if (((unchecked((int)(_state.instvol_r[(int)(chan)])) & RegisterGroupMask) == 0))
                            {
                                SetModulatorLevel(unchecked((int)(chan)), unchecked((int)(inst[2])));
                            }
                        }
                        break;
                    case 3:
                        for (chan = 0u; (chan < channelCount); chan++)
                        {
                            if (((unchecked((int)(_state.instvol_r[(int)(chan)])) & RegisterGroupMask) == 0))
                            {
                                SetWaveformsAndFeedback(unchecked((int)(chan)), unchecked((int)(inst[3])));
                            }
                        }
                        break;
                    case 4:
                        for (chan = 0u; (chan < channelCount); chan++)
                        {
                            if (((unchecked((int)(_state.instvol_r[(int)(chan)])) & RegisterGroupMask) == 0))
                            {
                                SetAttackDecayRates(unchecked((int)((chan * OperatorsPerChannel))), unchecked((int)(inst[4])));
                            }
                        }
                        break;
                    case 5:
                        for (chan = 0u; (chan < channelCount); chan++)
                        {
                            if (((unchecked((int)(_state.instvol_r[(int)(chan)])) & RegisterGroupMask) == 0))
                            {
                                SetAttackDecayRates(unchecked((int)(((chan * OperatorsPerChannel) + 1u))), unchecked((int)(inst[5])));
                            }
                        }
                        break;
                    case 6:
                        for (chan = 0u; (chan < channelCount); chan++)
                        {
                            if (((unchecked((int)(_state.instvol_r[(int)(chan)])) & RegisterGroupMask) == 0))
                            {
                                SetSustainReleaseRates(unchecked((int)((chan * OperatorsPerChannel))), unchecked((int)(inst[6])));
                            }
                        }
                        break;
                    case 7:
                        for (chan = 0u; (chan < channelCount); chan++)
                        {
                            if (((unchecked((int)(_state.instvol_r[(int)(chan)])) & RegisterGroupMask) == 0))
                            {
                                SetSustainReleaseRates(unchecked((int)(((chan * OperatorsPerChannel) + 1u))), unchecked((int)(inst[7])));
                            }
                        }
                        break;
                }
            }
        }
    }
}
