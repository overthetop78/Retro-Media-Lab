
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void AdvanceClockCycle(State chip, Span<int> buffer)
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
                ApplyModeRegisterWrite(chip);
                chip.rm_select++;
                if ((chip.rm_select > 5u))
                {
                    chip.rm_select = unchecked((uint)((5 + 1)));
                }
                if (((chip.cycles == 11u) && ((unchecked((int)(chip.rm_enable)) & RhythmEnableMask) == 128)))
                {
                    chip.rm_select = 0u;
                }
                PrepareEnvelopeParameters(chip);
                UpdateDacOutputs(chip);
                GenerateOperatorPhase(chip);
                CalculateOperatorOutput(chip);
                CalculatePhaseIncrement(chip);
                CalculateEnvelopeOutput(chip);
                UpdateEnvelopeKeyScaleAndLevel(chip);
                AdvanceEnvelopePhase(chip);
                AdvanceLfo(chip);
                AdvanceRhythmNoise(chip);
                PrepareOperatorParameters(chip);
                ApplyChannelRegisterWrite(chip);
                AdvancePortLatches(chip);
                chip.cycles = ((chip.cycles + 1u) % OperatorPhaseCount);
            }
        }
    }
}
