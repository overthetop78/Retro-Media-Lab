namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void KeyOn(ChannelState channel, int operatorIndex)
    {
        unchecked
        {
            OperatorState operatorState = channel.Operators[(int)(operatorIndex)];
            if (((!(operatorState.key != 0)) && (!(_state.OPN.SL3.key_csm != 0))))
            {
                operatorState.phase = unchecked((uint)(0));
                operatorState.ssgn = unchecked((byte)(0));
                if (((operatorState.ar + unchecked((uint)(operatorState.ksr))) < MaximumEnvelopeRegisterRate))
                {
                    operatorState.state = unchecked((byte)(((operatorState.volume <= 0) ? ((operatorState.sl == unchecked((uint)(0))) ? EnvelopePhase.Sustain : EnvelopePhase.Decay) : EnvelopePhase.Attack)));
                }
                else
                {
                    operatorState.volume = 0;
                    operatorState.state = unchecked((byte)(((operatorState.sl == unchecked((uint)(0))) ? EnvelopePhase.Sustain : EnvelopePhase.Decay)));
                }
                if ((((unchecked((int)(operatorState.ssg)) & SsgEnableMask) != 0) && ((unchecked((int)(operatorState.ssgn)) ^ (unchecked((int)(operatorState.ssg)) & SsgInvertMask)) != 0))) operatorState.vol_out = ((unchecked((uint)((SsgVolumeLimit - operatorState.volume))) & unchecked((uint)(EnvelopeMaximum))) + operatorState.tl); else operatorState.vol_out = (unchecked((uint)(operatorState.volume)) + operatorState.tl);
            }
            operatorState.key = unchecked((byte)(1));
        }
    }

    private void KeyOff(ChannelState channel, int operatorIndex)
    {
        unchecked
        {
            OperatorState operatorState = channel.Operators[(int)(operatorIndex)];
            if (((operatorState.key != 0) && (!(_state.OPN.SL3.key_csm != 0))))
            {
                if ((unchecked((int)(operatorState.state)) > (int)EnvelopePhase.Release))
                {
                    operatorState.state = unchecked((byte)(EnvelopePhase.Release));
                    if (((unchecked((int)(operatorState.ssg)) & SsgEnableMask) != 0))
                    {
                        if (((unchecked((int)(operatorState.ssgn)) ^ (unchecked((int)(operatorState.ssg)) & SsgInvertMask)) != 0)) operatorState.volume = ((SsgVolumeLimit - operatorState.volume) & EnvelopeMaximum);
                        if ((operatorState.volume >= SsgVolumeLimit))
                        {
                            operatorState.volume = EnvelopeMaximum;
                            operatorState.state = unchecked((byte)(EnvelopePhase.Off));
                        }
                        operatorState.vol_out = (unchecked((uint)(operatorState.volume)) + operatorState.tl);
                    }
                }
            }
            operatorState.key = unchecked((byte)(0));
        }
    }

    private void KeyOnCsm(ChannelState channel, int operatorIndex)
    {
        unchecked
        {
            OperatorState operatorState = channel.Operators[(int)(operatorIndex)];
            if (((!(operatorState.key != 0)) && (!(_state.OPN.SL3.key_csm != 0))))
            {
                operatorState.phase = unchecked((uint)(0));
                operatorState.ssgn = unchecked((byte)(0));
                if (((operatorState.ar + unchecked((uint)(operatorState.ksr))) < MaximumEnvelopeRegisterRate))
                {
                    operatorState.state = unchecked((byte)(((operatorState.volume <= 0) ? ((operatorState.sl == unchecked((uint)(0))) ? EnvelopePhase.Sustain : EnvelopePhase.Decay) : EnvelopePhase.Attack)));
                }
                else
                {
                    operatorState.volume = 0;
                    operatorState.state = unchecked((byte)(((operatorState.sl == unchecked((uint)(0))) ? EnvelopePhase.Sustain : EnvelopePhase.Decay)));
                }
                if ((((unchecked((int)(operatorState.ssg)) & SsgEnableMask) != 0) && ((unchecked((int)(operatorState.ssgn)) ^ (unchecked((int)(operatorState.ssg)) & SsgInvertMask)) != 0))) operatorState.vol_out = ((unchecked((uint)((SsgVolumeLimit - operatorState.volume))) & unchecked((uint)(EnvelopeMaximum))) + operatorState.tl); else operatorState.vol_out = (unchecked((uint)(operatorState.volume)) + operatorState.tl);
            }
        }
    }

    private void KeyOffCsm(ChannelState channel, int operatorIndex)
    {
        unchecked
        {
            OperatorState operatorState = channel.Operators[(int)(operatorIndex)];
            if ((!(operatorState.key != 0)))
            {
                if ((unchecked((int)(operatorState.state)) > (int)EnvelopePhase.Release))
                {
                    operatorState.state = unchecked((byte)(EnvelopePhase.Release));
                    if (((unchecked((int)(operatorState.ssg)) & SsgEnableMask) != 0))
                    {
                        if (((unchecked((int)(operatorState.ssgn)) ^ (unchecked((int)(operatorState.ssg)) & SsgInvertMask)) != 0)) operatorState.volume = ((SsgVolumeLimit - operatorState.volume) & EnvelopeMaximum);
                        if ((operatorState.volume >= SsgVolumeLimit))
                        {
                            operatorState.volume = EnvelopeMaximum;
                            operatorState.state = unchecked((byte)(EnvelopePhase.Off));
                        }
                        operatorState.vol_out = (unchecked((uint)(operatorState.volume)) + operatorState.tl);
                    }
                }
            }
        }
    }

    private void TriggerCsmKeyOn()
    {
        unchecked
        {
            ChannelState channel = _state.CH[SpecialChannelIndex];
            KeyOnCsm(channel, 0);
            KeyOnCsm(channel, 2);
            KeyOnCsm(channel, 1);
            KeyOnCsm(channel, 3);
            _state.OPN.SL3.key_csm = unchecked((byte)(CsmKeyOnMask));
        }
    }
}
