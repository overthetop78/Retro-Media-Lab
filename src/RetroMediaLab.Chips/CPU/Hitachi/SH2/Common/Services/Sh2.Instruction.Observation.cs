using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : ISh2Bus
{
    private readonly ISh2InstructionObserver? _instructionObserver;
    private bool ObserveInstructions => _instructionObserver?.InstructionObservationEnabled == true;

    private bool ObserveBeforeInstruction()
    {
        _instructionObserver!.BeforeInstruction(unchecked(PC - 4));
        if (_irqLevel == 0 || !InterruptReady || _branch != 0 || ID != 0) return false;
        interrupt((uint)_irqLevel, (uint)_irqVector);
        Sleeping = false;
        step(5);
        return true;
    }
}
