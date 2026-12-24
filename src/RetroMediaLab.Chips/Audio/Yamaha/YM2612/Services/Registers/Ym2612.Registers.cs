
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void set_det_mul(ChannelState CH, OperatorState SLOT, int v)
    {
        unchecked
        {
            SLOT.mul = unchecked((uint)((((v & OperatorFieldMask) != 0) ? ((v & OperatorFieldMask) * 2) : 1)));
            SLOT.DetuneIndex = (v >> 4) & DetuneIndexMask;
            CH.Operators[(int)(0)].Incr = InvalidPhaseIncrement;
        }
    }
    private void set_tl(OperatorState SLOT, int v)
    {
        unchecked
        {
            SLOT.tl = unchecked((uint)(((v & TotalLevelFieldMask) << (10 - 7))));
            if (((((unchecked((int)(SLOT.ssg)) & SsgEnableMask) != 0) && ((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & SsgInvertMask)) != 0)) && (unchecked((int)(SLOT.state)) > (int)EnvelopePhase.Release))) SLOT.vol_out = ((unchecked((uint)((SsgVolumeLimit - SLOT.volume))) & unchecked((uint)(EnvelopeMaximum))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
        }
    }
    private void set_ar_ksr(ChannelState CH, OperatorState SLOT, int v)
    {
        unchecked
        {
            byte old_KSR = SLOT.KSR;
            SLOT.ar = unchecked((uint)((((v & RateFieldMask) != 0) ? (32 + ((v & RateFieldMask) << 1)) : 0)));
            SLOT.KSR = unchecked((byte)((3 - (v >> 6))));
            if ((unchecked((int)(SLOT.KSR)) != unchecked((int)(old_KSR))))
            {
                CH.Operators[(int)(0)].Incr = InvalidPhaseIncrement;
            }
            if (((SLOT.ar + unchecked((uint)(SLOT.ksr))) < MaximumEnvelopeRegisterRate))
            {
                SLOT.eg_sh_ar = EnvelopeRateShiftTable[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))];
                SLOT.eg_sel_ar = EnvelopeRateSelectTable[(int)((SLOT.ar + unchecked((uint)(SLOT.ksr))))];
            }
            else
            {
                SLOT.eg_sh_ar = unchecked((byte)(0));
                SLOT.eg_sel_ar = MaximumEnvelopeStepSelector;
            }
        }
    }
    private void set_dr(OperatorState SLOT, int v)
    {
        unchecked
        {
            SLOT.d1r = unchecked((uint)((((v & RateFieldMask) != 0) ? (32 + ((v & RateFieldMask) << 1)) : 0)));
            SLOT.eg_sh_d1r = EnvelopeRateShiftTable[(int)((SLOT.d1r + unchecked((uint)(SLOT.ksr))))];
            SLOT.eg_sel_d1r = EnvelopeRateSelectTable[(int)((SLOT.d1r + unchecked((uint)(SLOT.ksr))))];
        }
    }
    private void set_sr(OperatorState SLOT, int v)
    {
        unchecked
        {
            SLOT.d2r = unchecked((uint)((((v & RateFieldMask) != 0) ? (32 + ((v & RateFieldMask) << 1)) : 0)));
            SLOT.eg_sh_d2r = EnvelopeRateShiftTable[(int)((SLOT.d2r + unchecked((uint)(SLOT.ksr))))];
            SLOT.eg_sel_d2r = EnvelopeRateSelectTable[(int)((SLOT.d2r + unchecked((uint)(SLOT.ksr))))];
        }
    }
    private void set_sl_rr(OperatorState SLOT, int v)
    {
        unchecked
        {
            SLOT.sl = SustainLevelTable[(int)((v >> 4))];
            if (((unchecked((int)(SLOT.state)) == (int)EnvelopePhase.Decay) && (SLOT.volume >= unchecked((int)(SLOT.sl))))) SLOT.state = unchecked((byte)(EnvelopePhase.Sustain));
            SLOT.rr = unchecked((uint)((34 + ((v & OperatorFieldMask) << 2))));
            SLOT.eg_sh_rr = EnvelopeRateShiftTable[(int)((SLOT.rr + unchecked((uint)(SLOT.ksr))))];
            SLOT.eg_sel_rr = EnvelopeRateSelectTable[(int)((SLOT.rr + unchecked((uint)(SLOT.ksr))))];
        }
    }
    private void OPNWriteReg(int r, int v)
    {
        unchecked
        {
            ChannelState CH;
            OperatorState SLOT;
            byte c = unchecked((byte)((r & ChannelWithinBankMask)));
            if ((unchecked((int)(c)) == UnusedChannelCode)) return;
            if ((r >= SecondBankMask)) c += ChannelsPerBank;
            CH = _state.CH[(int)(c)];
            SLOT = CH.Operators[(int)(((r >> 2) & 3))];
            switch ((r & OperatorRegisterGroupMask))
            {
                case DetuneMultiplierGroup:
                    set_det_mul(CH, SLOT, v);
                    break;
                case TotalLevelGroup:
                    set_tl(SLOT, v);
                    break;
                case AttackRateGroup:
                    set_ar_ksr(CH, SLOT, v);
                    break;
                case DecayRateGroup:
                    set_dr(SLOT, v);
                    SLOT.AMmask = unchecked((uint)((((v & 128) != 0) ? (~0) : 0)));
                    break;
                case SustainRateGroup:
                    set_sr(SLOT, v);
                    break;
                case ReleaseRateGroup:
                    set_sl_rr(SLOT, v);
                    break;
                case SsgEnvelopeGroup:
                    SLOT.ssg = unchecked((byte)((v & OperatorFieldMask)));
                    if ((unchecked((int)(SLOT.state)) > (int)EnvelopePhase.Release))
                    {
                        if ((((unchecked((int)(SLOT.ssg)) & SsgEnableMask) != 0) && ((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & SsgInvertMask)) != 0))) SLOT.vol_out = ((unchecked((uint)((SsgVolumeLimit - SLOT.volume))) & unchecked((uint)(EnvelopeMaximum))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                    }
                    break;
                case FrequencyGroup:
                    switch (((r >> 2) & 3))
                    {
                        case 0:
                            {
                                uint fn = ((unchecked((uint)((unchecked((int)(_state.OPN.Control.fn_h)) & 7))) << 8) + unchecked((uint)(v)));
                                byte blk = unchecked((byte)((unchecked((int)(_state.OPN.Control.fn_h)) >> 3)));
                                CH.kcode = unchecked((byte)(((unchecked((int)(blk)) << 2) | unchecked((int)(FrequencyKeyCodeTable[(int)((fn >> 7))])))));
                                CH.fc = ((fn << unchecked((int)(blk))) >> 1);
                                CH.block_fnum = (unchecked((uint)((unchecked((int)(blk)) << 11))) | fn);
                                CH.Operators[(int)(0)].Incr = InvalidPhaseIncrement;
                                break;
                            }
                        case 1:
                            _state.OPN.Control.fn_h = unchecked((byte)((v & FrequencyHighFieldMask)));
                            break;
                        case 2:
                            if ((r < SecondBankMask))
                            {
                                uint fn = ((unchecked((uint)((unchecked((int)(_state.OPN.SL3.fn_h)) & 7))) << 8) + unchecked((uint)(v)));
                                byte blk = unchecked((byte)((unchecked((int)(_state.OPN.SL3.fn_h)) >> 3)));
                                _state.OPN.SL3.kcode[(int)(c)] = unchecked((byte)(((unchecked((int)(blk)) << 2) | unchecked((int)(FrequencyKeyCodeTable[(int)((fn >> 7))])))));
                                _state.OPN.SL3.fc[(int)(c)] = ((fn << unchecked((int)(blk))) >> 1);
                                _state.OPN.SL3.block_fnum[(int)(c)] = (unchecked((uint)((unchecked((int)(blk)) << 11))) | fn);
                                _state.CH[SpecialChannelIndex].Operators[(int)(0)].Incr = InvalidPhaseIncrement;
                            }
                            break;
                        case 3:
                            if ((r < SecondBankMask)) _state.OPN.SL3.fn_h = unchecked((byte)((v & FrequencyHighFieldMask)));
                            break;
                    }
                    break;
                case ChannelControlGroup:
                    switch (((r >> 2) & 3))
                    {
                        case 0:
                            {
                                CH.ALGO = unchecked((byte)((v & 7)));
                                CH.FB = unchecked((byte)((10 - ((v >> 3) & 7))));
                                setup_connection(CH, unchecked((int)(c)));
                                break;
                            }
                        case 1:
                            CH.pms = ((v & 7) * 32);
                            CH.ams = LfoAmplitudeDepthShiftTable[(int)(((v >> 4) & 3))];
                            _state.OPN.pan[(int)((unchecked((int)(c)) * 2))] = (((v & 128) != 0) ? 4294967295u : unchecked((uint)(0)));
                            _state.OPN.pan[(int)(((unchecked((int)(c)) * 2) + 1))] = (((v & 64) != 0) ? 4294967295u : unchecked((uint)(0)));
                            break;
                    }
                    break;
            }
        }
    }
}
