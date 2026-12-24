
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void update_ssg_eg_channels(ChannelState[] channels)
    {
        unchecked
        {
            foreach (ChannelState CH in channels)
            {
                foreach (OperatorState SLOT in CH.Operators)
                {
                    if (((((unchecked((int)(SLOT.ssg)) & SsgEnableMask) != 0) && (SLOT.volume >= SsgVolumeLimit)) && (unchecked((int)(SLOT.state)) > (int)EnvelopePhase.Release)))
                    {
                        if (((unchecked((int)(SLOT.ssg)) & SsgHoldMask) != 0))
                        {
                            if (((unchecked((int)(SLOT.ssg)) & SsgAlternateMask) != 0)) SLOT.ssgn = unchecked((byte)(SsgInvertMask));
                            if (((unchecked((int)(SLOT.state)) != (int)EnvelopePhase.Attack) && (!((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & SsgInvertMask)) != 0)))) SLOT.volume = EnvelopeMaximum;
                        }
                        else
                        {
                            if (((unchecked((int)(SLOT.ssg)) & SsgAlternateMask) != 0)) SLOT.ssgn ^= unchecked((byte)(SsgInvertMask)); else SLOT.phase = unchecked((uint)(0));
                            if ((unchecked((int)(SLOT.state)) != (int)EnvelopePhase.Attack))
                            {
                                if (((SLOT.ar + unchecked((uint)(SLOT.ksr))) < MaximumEnvelopeRegisterRate))
                                {
                                    SLOT.state = unchecked((byte)(((SLOT.volume <= 0) ? ((SLOT.sl == unchecked((uint)(0))) ? EnvelopePhase.Sustain : EnvelopePhase.Decay) : EnvelopePhase.Attack)));
                                }
                                else
                                {
                                    SLOT.volume = 0;
                                    SLOT.state = unchecked((byte)(((SLOT.sl == unchecked((uint)(0))) ? EnvelopePhase.Sustain : EnvelopePhase.Decay)));
                                }
                            }
                        }
                        if (((unchecked((int)(SLOT.ssgn)) ^ (unchecked((int)(SLOT.ssg)) & SsgInvertMask)) != 0)) SLOT.vol_out = ((unchecked((uint)((SsgVolumeLimit - SLOT.volume))) & unchecked((uint)(EnvelopeMaximum))) + SLOT.tl); else SLOT.vol_out = (unchecked((uint)(SLOT.volume)) + SLOT.tl);
                    }
                }
            }
        }
    }
}
