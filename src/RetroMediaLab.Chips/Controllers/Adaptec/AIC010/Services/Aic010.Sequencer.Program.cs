using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010Sequencer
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
        if ((address & C.StateMask) == state)
        {
            switch (offset / C.StateCount)
            {
                case C.NextColumn: currentNext = value; break;
                case C.ControlColumn: currentControl = value; break;
                case C.CountColumn: currentCount = value; break;
                case C.DataColumn: currentData = value; break;
            }
        }
        return true;
    }

    private static bool TryProgramOffset(byte address, out int offset)
    {
        var relative = address - C.RamBase;
        var slot = relative & C.StateMask;
        if (relative < 0 || slot >= C.StateCount) { offset = 0; return false; }
        offset = relative / C.ColumnStride * C.StateCount + slot;
        return true;
    }
}
