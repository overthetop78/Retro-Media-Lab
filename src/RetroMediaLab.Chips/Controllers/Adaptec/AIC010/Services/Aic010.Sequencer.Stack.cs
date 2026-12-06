using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010Sequencer
{
    private void Push(byte value)
    {
        if (stackCount == C.StackLength)
        {
            stack.AsSpan(1).CopyTo(stack);
            stackCount--;
        }
        stack[stackCount++] = value;
    }

    public bool TryPop(out byte value)
    {
        if (stackCount == 0) { value = 0; return false; }
        value = stack[--stackCount];
        return true;
    }
}
