using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private ulong PortableVariant => (_cycleRatio << Z80InstructionCompilationConstants.CycleRatioShift)
        | checked((uint)_cycleShift);

    private ulong PortableMode => _executionState.Continuation == (uint)Z80InstructionCompilationConstants.Stage.Boundary
        ? (uint)Z80InstructionCompilationConstants.Stage.Boundary
        : _executionState.Continuation
            | (ulong)_executionState.OpcodePage << Z80InstructionCompilationConstants.PageKeyShift
            | (ulong)_executionState.Opcode << Z80InstructionCompilationConstants.OpcodeKeyShift;

    private Dynarec.TranslationLocation UpdateExecutionLocation()
    {
        _executionState.Mode = PortableMode;
        _executionState.Variant = PortableVariant;
        return new(unchecked((uint)PCD), _executionState.Mode, _executionState.Variant, 0);
    }

    private void AbandonPortable()
        => _executionState.Continuation = (uint)Z80InstructionCompilationConstants.Stage.Boundary;
}
