using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private uint _instructionCycles;

    private uint InstructionCyclesBefore(int guestOffset)
    {
        uint cycles = _block.InstructionCyclesBefore[guestOffset];
        return (uint)MathF.Round(cycles * Sh4CompilationConstants.NominalClockMegahertz /
            Math.Max(1f, _block.TimingClockMegahertz), MidpointRounding.AwayFromZero);
    }

    internal Dynarec.IrRegion Compile(ReadOnlySpan<byte> snapshot, ReadOnlySpan<Dynarec.CodeDependency> dependencies,
        uint codeAddress, ReadOnlySpan<byte> rawCode)
    {
        if (_block.GuestCycles == 0 || snapshot.IsEmpty ||
            (!rawCode.IsEmpty && rawCode.Length != _block.GuestCodeSize))
            throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        bool resumed = _key.Continuation != 0;
        int firstOperation = 0;
        int previousOffset = -1;
        uint checkpointCycles = 0;
        if (resumed)
        {
            uint point = _key.Continuation - 1;
            int index = checked((int)(point / Sh4CompilationConstants.ResumeKinds));
            int kind = checked((int)(point % Sh4CompilationConstants.ResumeKinds));
            if ((uint)index >= (uint)_block.Opcodes.Count)
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            Sh4ShilOpcode completed = _block.Opcodes[index];
            previousOffset = completed.GuestOffset;
            _instructionCycles = InstructionCyclesBefore(completed.GuestOffset);
            checkpointCycles = InstructionCyclesBefore(completed.DelaySlot
                ? completed.GuestOffset - sizeof(ushort) : completed.GuestOffset);
            _chargedCycles = checkpointCycles;
            _b.AddDependency(new(Sh4CompilationConstants.ContinuationCodeSpace, _recipe, 1, _recipe));
            _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                immediate: checked(_block.GuestCycles - _chargedCycles), auxiliary: _b.AddExit(_key, [], true));
            if (CompleteResumedOperation(completed, kind)) return FinishRegion();
            firstOperation = index + 1;
        }
        else
        {
            foreach (var dependency in dependencies) _b.AddDependency(dependency);
            Checkpoint(_key.Pc, 0);
            StoreState(Sh4CompilationConstants.InstructionPointOffset, Constant(_key.Pc));
            if (!rawCode.IsEmpty) CheckCapturedCode(codeAddress, rawCode);
            ContextWord(Sh4ContextLayout.CycleCounter,
                Sub(ContextWord(Sh4ContextLayout.CycleCounter), U(_block.GuestCycles)));
            StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(_block.GuestCycles));
        }
        for (int index = firstOperation; index < _block.Opcodes.Count; index++)
        {
            Sh4ShilOpcode op = _block.Opcodes[index];
            _operationIndex = index;
            uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
            if (previousOffset != op.GuestOffset)
            {
                if (resumed && !op.DelaySlot)
                {
                    uint resumeCyclesBefore = InstructionCyclesBefore(op.GuestOffset);
                    StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(_block.GuestCycles - resumeCyclesBefore));
                    Charge(resumeCyclesBefore);
                    _b.Exit(Dynarec.ExitReason.Stop, Destination(U(pc)));
                    return FinishRegion();
                }
                if (op.DelaySlot && previousOffset != op.GuestOffset - sizeof(ushort))
                {
                    int branchOffset = op.GuestOffset - sizeof(ushort);
                    checkpointCycles = InstructionCyclesBefore(branchOffset);
                    uint branchPc = unchecked(_block.VirtualAddress + (uint)branchOffset);
                    StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(_block.GuestCycles - checkpointCycles));
                    Checkpoint(branchPc, checkpointCycles);
                }
                uint before = InstructionCyclesBefore(op.GuestOffset);
                _instructionCycles = before;
                StoreState(Sh4CompilationConstants.InstructionPointOffset,
                    Constant((ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL)));
                if (!op.DelaySlot)
                {
                    StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(_block.GuestCycles - before));
                    Checkpoint(pc, before);
                    checkpointCycles = before;
                }
                previousOffset = op.GuestOffset;
            }
            if (TryEmitTypedFloating(op)) continue;
            if (op.Operation == shop_ifb)
            {
                if (op.Source1.Immediate != 0)
                    ContextWord(Sh4ContextLayout.Pc, U(op.Source2.Immediate));
                Dynarec.Value failed = CallValue(Sh4CompilationConstants.Helper.Fallback, Dynarec.DataType.I32,
                    U(op.Source3.Immediate), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
                Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), Dynarec.ExitReason.Stop, _instructionCycles);
                continue;
            }
            if (!(TryEmitInteger(op) || TryEmitCarry(op) || TryEmitComparison(op) ||
                  TryEmitDivision(op) || TryEmitMemory(op) || TryEmitControl(op) ||
                  TryEmitFloating(op) || TryEmitSpecialFloating(op)))
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        }
        StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(0));
        Charge(_block.GuestCycles);
        _chargedCycles = _block.GuestCycles;
        int next = FinishGuestBlock();
        Dynarec.Value mmu = EmitBinary(Dynarec.IrOp.And,
            LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64), Constant(Sh4CompilationConstants.MmuMode), Dynarec.DataType.I64);
        Dynarec.Value translated = EmitBinary(Dynarec.IrOp.LessUnsigned, Constant(0UL), mmu, Dynarec.DataType.I32);
        Guard(translated, next, Dynarec.ExitReason.Stop, _block.GuestCycles);
        _b.Exit(Dynarec.ExitReason.None, next);
        return FinishRegion();
    }
}
