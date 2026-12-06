
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void OPLL_Clock(State chip, Span<int> buffer)
        {
            unchecked
            {
                buffer[0] = chip.output_m;
                buffer[1] = chip.output_r;


                if ((chip.cycles == 0u))
                {
                    chip.lfo_am_out = unchecked((byte)(((unchecked((int)(chip.lfo_am_counter)) >> 3) & 15)));
                }
                chip.rm_enable >>= 1;
                OPLL_DoModeWrite(chip);
                chip.rm_select++;
                if ((chip.rm_select > 5u))
                {
                    chip.rm_select = unchecked((uint)((5 + 1)));
                }
                if (((chip.cycles == 11u) && ((unchecked((int)(chip.rm_enable)) & 128) == 128)))
                {
                    chip.rm_select = 0u;
                }
                OPLL_PreparePatch1(chip);
                OPLL_Channel(chip);
                OPLL_PhaseGenerate(chip);
                OPLL_Operator(chip);
                OPLL_PhaseCalcIncrement(chip);
                OPLL_EnvelopeOutput(chip);
                OPLL_EnvelopeKSLTL(chip);
                OPLL_EnvelopeGenerate(chip);
                OPLL_DoLFO(chip);
                OPLL_DoRhythm(chip);
                OPLL_PreparePatch2(chip);
                OPLL_DoRegWrite(chip);
                OPLL_DoIO(chip);
                chip.cycles = ((chip.cycles + 1u) % 18u);
            }
        }
    }
}
