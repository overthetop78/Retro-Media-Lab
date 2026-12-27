using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

internal sealed partial class Aic010Sequencer
{
    public bool TryReadProgram(byte address, out byte value)
    {
        if (!TryProgramOffset(address, out var offset)) { value = 0; return false; }
        value = program[offset];
        return true;
    }

    public bool TryWriteProgram(byte address, byte value)
    {
        if (!TryProgramOffset(address, out var offset)) return false;
        program[offset] = value;
        if ((address & Aic010SequencerConstants.StateMask) == state)
        {
            switch (offset / Aic010SequencerConstants.StateCount)
            {
                case Aic010SequencerConstants.NextColumn: currentNext = value; break;
                case Aic010SequencerConstants.ControlColumn: currentControl = value; break;
                case Aic010SequencerConstants.CountColumn: currentCount = value; break;
                case Aic010SequencerConstants.DataColumn: currentData = value; break;
            }
        }
        return true;
    }

    private static bool TryProgramOffset(byte address, out int offset)
    {
        var relative = address - Aic010SequencerConstants.RamBase;
        var slot = relative & Aic010SequencerConstants.StateMask;
        if (relative < 0 || slot >= Aic010SequencerConstants.StateCount) { offset = 0; return false; }
        offset = relative / Aic010SequencerConstants.ColumnStride * Aic010SequencerConstants.StateCount + slot;
        return true;
    }
}
