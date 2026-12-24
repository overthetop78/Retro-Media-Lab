
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_EnvelopeSSGEG(State chip)
    {
        unchecked
        {
            uint slot = chip.cycles;
            byte direction = unchecked((byte)(0));
            chip.eg_ssg_pgrst_latch[(int)(slot)] = unchecked((byte)(0));
            chip.eg_ssg_repeat_latch[(int)(slot)] = unchecked((byte)(0));
            chip.eg_ssg_hold_up_latch[(int)(slot)] = unchecked((byte)(0));
            if (((unchecked((int)(chip.ssg_eg[(int)(slot)])) & SsgEnableMask) != 0))
            {
                direction = chip.eg_ssg_dir[(int)(slot)];
                if (((unchecked((int)(chip.eg_level[(int)(slot)])) & SsgLevelLimit) != 0))
                {
                    if (((unchecked((int)(chip.ssg_eg[(int)(slot)])) & SsgRepeatHoldMask) == 0))
                    {
                        chip.eg_ssg_pgrst_latch[(int)(slot)] = unchecked((byte)(1));
                    }
                    if (((unchecked((int)(chip.ssg_eg[(int)(slot)])) & SsgHoldMask) == 0))
                    {
                        chip.eg_ssg_repeat_latch[(int)(slot)] = unchecked((byte)(1));
                    }
                    if (((unchecked((int)(chip.ssg_eg[(int)(slot)])) & SsgRepeatHoldMask) == SsgAlternateMask))
                    {
                        direction ^= unchecked((byte)(1));
                    }
                    if (((unchecked((int)(chip.ssg_eg[(int)(slot)])) & SsgRepeatHoldMask) == SsgRepeatHoldMask))
                    {
                        direction = unchecked((byte)(1));
                    }
                }
                if (((chip.eg_kon_latch[(int)(slot)] != 0) && (((unchecked((int)(chip.ssg_eg[(int)(slot)])) & SsgShapeMask) == SsgInvertedHoldShape) || ((unchecked((int)(chip.ssg_eg[(int)(slot)])) & SsgShapeMask) == SsgRepeatHoldMask))))
                {
                    chip.eg_ssg_hold_up_latch[(int)(slot)] = unchecked((byte)(1));
                }
                direction &= chip.eg_kon[(int)(slot)];
            }
            chip.eg_ssg_dir[(int)(slot)] = direction;
            chip.eg_ssg_enable[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.ssg_eg[(int)(slot)])) >> SsgEnableShift) & 1)));
            chip.eg_ssg_inv[(int)(slot)] = unchecked((byte)(((unchecked((int)(chip.eg_ssg_dir[(int)(slot)])) ^ (((unchecked((int)(chip.ssg_eg[(int)(slot)])) >> SsgInvertShift) & 1) & ((unchecked((int)(chip.ssg_eg[(int)(slot)])) >> SsgEnableShift) & 1))) & unchecked((int)(chip.eg_kon[(int)(slot)])))));
        }
    }
}
