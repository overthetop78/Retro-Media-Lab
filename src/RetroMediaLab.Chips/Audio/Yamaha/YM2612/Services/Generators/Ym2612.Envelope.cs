
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void advance_eg_channels(ChannelState[] channels, uint eg_cnt)
    {
        unchecked
        {
            foreach (ChannelState CH in channels)
            {
                foreach (OperatorState SLOT in CH.Operators)
                {
                    switch (SLOT.state)
                    {
                        case (byte)EnvelopePhase.Attack:
                            {
                                if ((!((eg_cnt & unchecked((uint)(((1 << unchecked((int)(SLOT.eg_sh_ar))) - 1)))) != 0)))
                                {
                                    SLOT.volume += (((~SLOT.volume) * unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(SLOT.eg_sel_ar)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_ar))) & unchecked((uint)(7)))))]))) >> 4);
                                    if ((SLOT.volume <= 0))
                                    {
                                        SLOT.volume = 0;
                                        SLOT.state = unchecked((byte)(((SLOT.sl == unchecked((uint)(0))) ? EnvelopePhase.Sustain : EnvelopePhase.Decay)));
                                    }
                                    if ((((unchecked((int)(SLOT.ssg)) & SsgEnableMask) != 0) && ((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & SsgInvertMask)) != 0))) SLOT.vol_out = ((unchecked((uint)((SsgVolumeLimit - SLOT.volume))) & unchecked((uint)(EnvelopeMaximum))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                }
                                break;
                            }
                        case (byte)EnvelopePhase.Decay:
                            {
                                if ((!((eg_cnt & unchecked((uint)(((1 << unchecked((int)(SLOT.eg_sh_d1r))) - 1)))) != 0)))
                                {
                                    if (((unchecked((int)(SLOT.ssg)) & SsgEnableMask) != 0))
                                    {
                                        if ((SLOT.volume < SsgVolumeLimit))
                                        {
                                            SLOT.volume += (4 * unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(SLOT.eg_sel_d1r)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_d1r))) & unchecked((uint)(7)))))])));
                                            if (((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & SsgInvertMask)) != 0)) SLOT.vol_out = ((unchecked((uint)((SsgVolumeLimit - SLOT.volume))) & unchecked((uint)(EnvelopeMaximum))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                        }
                                    }
                                    else
                                    {
                                        SLOT.volume += unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(SLOT.eg_sel_d1r)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_d1r))) & unchecked((uint)(7)))))]));
                                        SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                    }
                                    if ((SLOT.volume >= unchecked((int)(SLOT.sl)))) SLOT.state = unchecked((byte)(EnvelopePhase.Sustain));
                                }
                                break;
                            }
                        case (byte)EnvelopePhase.Sustain:
                            {
                                if ((!((eg_cnt & unchecked((uint)(((1 << unchecked((int)(SLOT.eg_sh_d2r))) - 1)))) != 0)))
                                {
                                    if (((unchecked((int)(SLOT.ssg)) & SsgEnableMask) != 0))
                                    {
                                        if ((SLOT.volume < SsgVolumeLimit))
                                        {
                                            SLOT.volume += (4 * unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(SLOT.eg_sel_d2r)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_d2r))) & unchecked((uint)(7)))))])));
                                            if (((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & SsgInvertMask)) != 0)) SLOT.vol_out = ((unchecked((uint)((SsgVolumeLimit - SLOT.volume))) & unchecked((uint)(EnvelopeMaximum))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                        }
                                    }
                                    else
                                    {
                                        SLOT.volume += unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(SLOT.eg_sel_d2r)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_d2r))) & unchecked((uint)(7)))))]));
                                        if ((SLOT.volume >= EnvelopeMaximum)) SLOT.volume = EnvelopeMaximum;
                                        SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                    }
                                }
                                break;
                            }
                        case (byte)EnvelopePhase.Release:
                            {
                                if ((!((eg_cnt & unchecked((uint)(((1 << unchecked((int)(SLOT.eg_sh_rr))) - 1)))) != 0)))
                                {
                                    if (((unchecked((int)(SLOT.ssg)) & SsgEnableMask) != 0))
                                    {
                                        if ((SLOT.volume < SsgVolumeLimit)) SLOT.volume += (4 * unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(SLOT.eg_sel_rr)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_rr))) & unchecked((uint)(7)))))])));
                                        if ((SLOT.volume >= SsgVolumeLimit))
                                        {
                                            SLOT.volume = EnvelopeMaximum;
                                            SLOT.state = unchecked((byte)(EnvelopePhase.Off));
                                        }
                                    }
                                    else
                                    {
                                        SLOT.volume += unchecked((int)(EnvelopeIncrementTable[(int)((unchecked((uint)(SLOT.eg_sel_rr)) + ((eg_cnt >> unchecked((int)(SLOT.eg_sh_rr))) & unchecked((uint)(7)))))]));
                                        if ((SLOT.volume >= EnvelopeMaximum))
                                        {
                                            SLOT.volume = EnvelopeMaximum;
                                            SLOT.state = unchecked((byte)(EnvelopePhase.Off));
                                        }
                                    }
                                    SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                                }
                                break;
                            }
                    }
                }
            }
        }
    }
}
