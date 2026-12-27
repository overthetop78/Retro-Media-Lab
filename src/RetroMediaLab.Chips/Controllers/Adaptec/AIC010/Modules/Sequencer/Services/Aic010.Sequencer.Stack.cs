using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

internal sealed partial class Aic010Sequencer
{
    private void Push(byte value)
    {
        if (stackCount == Aic010SequencerConstants.StackLength)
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
