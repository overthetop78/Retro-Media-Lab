
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void SetKey(OperatorState operatorState, uint keyMask)
        {
            unchecked
            {
                if ((!(operatorState.key != 0)))
                {
                    operatorState.state = (byte)EnvelopePhase.Damp;
                }
                operatorState.key |= keyMask;
            }
        }
        private void ClearKey(OperatorState operatorState, uint retainedKeysMask)
        {
            unchecked
            {
                if ((operatorState.key != 0))
                {
                    operatorState.key &= retainedKeysMask;
                    if ((!(operatorState.key != 0)))
                    {
                        operatorState.state = unchecked((byte)((((operatorState.volume & EnvelopeResolutionMask) == (EnvelopeMaximum & EnvelopeResolutionMask)) ? (byte)EnvelopePhase.Off : (byte)EnvelopePhase.Release)));
                    }
                }
            }
        }
        private void AdvanceEnvelope()
        {
            unchecked
            {
                ChannelState CH;
                OperatorState op;
                _state.eg_timer += _state.eg_timer_add;
                while ((_state.eg_timer >= _state.eg_timer_overflow))
                {
                    _state.eg_timer -= _state.eg_timer_overflow;
                    _state.eg_cnt++;
                    for (int channel = 0; channel < SampleChannelCount; channel++)
                    {
                        CH = _state.Channels[channel];
                        for (int slot = 0; slot < OperatorsPerChannel; slot++)
                        {
                            op = CH.Operators[slot];
                            switch (op.state)
                            {
                                case (byte)EnvelopePhase.Damp:
                                    if (((op.volume & EnvelopeResolutionMask) == (EnvelopeMaximum & EnvelopeResolutionMask)))
                                    {
                                        op.state = (byte)EnvelopePhase.Attack;
                                        if (((op.ar + unchecked((uint)(op.ksr))) >= ImmediateAttackRate))
                                        {
                                            op.volume = 0;
                                        }
                                        if ((slot != 0))
                                        {
                                            CH.Operators[(int)(0)].phase = (CH.Operators[(int)(1)].phase = unchecked((uint)(0)));
                                        }
                                    }
                                    else if ((!((_state.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_dp))) - 1)))) != 0)))
                                    {
                                        op.volume += unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(op.eg_sel_dp)) + ((_state.eg_cnt >> unchecked((int)(op.eg_sh_dp))) & EnvelopeRateStepMask)))]));
                                    }
                                    break;
                                case (byte)EnvelopePhase.Attack:
                                    if ((op.volume == 0))
                                    {
                                        op.state = (byte)EnvelopePhase.Decay;
                                    }
                                    else if ((!((_state.eg_cnt & unchecked((uint)((((1 << unchecked((int)(op.eg_sh_ar))) - 1) & EnvelopeResolutionMask)))) != 0)))
                                    {
                                        op.volume += (((~op.volume) * unchecked((int)(EnvelopeAttackMultiplierTable[(int)((unchecked((uint)(op.eg_sel_ar)) + ((_state.eg_cnt >> unchecked((int)(op.eg_sh_ar))) & EnvelopeRateStepMask)))]))) >> 4);
                                    }
                                    break;
                                case (byte)EnvelopePhase.Decay:
                                    if ((unchecked((uint)((op.volume & SustainResolutionMask))) == op.sl))
                                    {
                                        op.state = (byte)EnvelopePhase.Sustain;
                                    }
                                    else if ((!((_state.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_dr))) - 1)))) != 0)))
                                    {
                                        op.volume += unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(op.eg_sel_dr)) + ((_state.eg_cnt >> unchecked((int)(op.eg_sh_dr))) & EnvelopeRateStepMask)))]));
                                        if (((op.volume & EnvelopeResolutionMask) == (EnvelopeMaximum & EnvelopeResolutionMask)))
                                        {
                                            op.state = (byte)EnvelopePhase.Off;
                                        }
                                    }
                                    break;
                                case (byte)EnvelopePhase.Sustain:
                                    if ((op.eg_type != 0))
                                    {

                                    }
                                    else
                                    {
                                        if ((!((_state.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_rr))) - 1)))) != 0)))
                                        {
                                            op.volume += unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(op.eg_sel_rr)) + ((_state.eg_cnt >> unchecked((int)(op.eg_sh_rr))) & EnvelopeRateStepMask)))]));
                                            if (((op.volume & EnvelopeResolutionMask) == (EnvelopeMaximum & EnvelopeResolutionMask)))
                                            {
                                                op.state = (byte)EnvelopePhase.Off;
                                            }
                                        }
                                    }
                                    break;
                                case (byte)EnvelopePhase.Release:
                                    if (((slot != 0) || (((unchecked((int)(_state.rhythm)) & RhythmModeMask) != 0) && (channel >= BassDrumChannel))))
                                    {
                                        if ((op.eg_type != 0))
                                        {
                                            if ((CH.sus != 0))
                                            {
                                                if ((!((_state.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_rs))) - 1)))) != 0)))
                                                {
                                                    op.volume += unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(op.eg_sel_rs)) + ((_state.eg_cnt >> unchecked((int)(op.eg_sh_rs))) & EnvelopeRateStepMask)))]));
                                                    if (((op.volume & EnvelopeResolutionMask) == (EnvelopeMaximum & EnvelopeResolutionMask)))
                                                    {
                                                        op.state = (byte)EnvelopePhase.Off;
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                if ((!((_state.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_rr))) - 1)))) != 0)))
                                                {
                                                    op.volume += unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(op.eg_sel_rr)) + ((_state.eg_cnt >> unchecked((int)(op.eg_sh_rr))) & EnvelopeRateStepMask)))]));
                                                    if (((op.volume & EnvelopeResolutionMask) == (EnvelopeMaximum & EnvelopeResolutionMask)))
                                                    {
                                                        op.state = (byte)EnvelopePhase.Off;
                                                    }
                                                }
                                            }
                                        }
                                        else
                                        {
                                            if ((!((_state.eg_cnt & unchecked((uint)(((1 << unchecked((int)(op.eg_sh_rs))) - 1)))) != 0)))
                                            {
                                                op.volume += unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(op.eg_sel_rs)) + ((_state.eg_cnt >> unchecked((int)(op.eg_sh_rs))) & EnvelopeRateStepMask)))]));
                                                if (((op.volume & EnvelopeResolutionMask) == (EnvelopeMaximum & EnvelopeResolutionMask)))
                                                {
                                                    op.state = (byte)EnvelopePhase.Off;
                                                }
                                            }
                                        }
                                    }
                                    break;
                                case (byte)EnvelopePhase.Off:
                                    op.volume = EnvelopeMaximum;
                                    break;
                                default:
                                    break;
                            }
                        }
                    }
                }
            }
        }
    }
}
