using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private uint _instructionCycles;
    private uint _dispatchIssue;

    private void PublishIssueState(uint state)
    {
        _dispatchIssue = state;
        ContextWord(Sh4ContextLayout.IssueState, U(state));
    }

    private uint InstructionCyclesBefore(int guestOffset) =>
        _block.ScaleCycles(_block.InstructionTimingBefore[guestOffset].Cycles);

    private void LimitToSlice()
    {
        if (_block.EndsAtDeadline || _block.CyclesBeforeLast == 0) return;
        // A branch and its delay slot finish together. Reuse the full block
        // whenever even its last instruction starts before the deadline.
        Dynarec.Value remaining = ContextWord(Sh4ContextLayout.CycleCounter);
        Dynarec.Value fits = EmitBinary(Dynarec.IrOp.LessSigned,
            U(_block.CyclesBeforeLast), remaining, Dynarec.DataType.I32);
        int full = _b.CreateBlock(), prefix = _b.CreateBlock();
        _b.Branch(fits, full, prefix);
        _b.SelectBlock(prefix);
        Dynarec.Value budget = EmitBinary(Dynarec.IrOp.ShiftLeft, Extend(remaining, false),
            U(Sh4CompilationConstants.BudgetShift), Dynarec.DataType.I64);
        Dynarec.Value prefixAddress = EmitBinary(Dynarec.IrOp.Or, Constant(_root.Pc), budget, Dynarec.DataType.I64);
        int exit = _b.AddExit(_root, [], true, [new(Dynarec.LocationField.Pc, prefixAddress)]);
        _b.Exit(Dynarec.ExitReason.None, exit);
        _b.SelectBlock(full);
    }

    internal Dynarec.IrRegion Compile(ReadOnlySpan<byte> snapshot, ReadOnlySpan<Dynarec.CodeDependency> dependencies,
        uint codeAddress, ReadOnlySpan<byte> rawCode)
    {
        if (snapshot.IsEmpty ||
            (!rawCode.IsEmpty && rawCode.Length != _block.GuestCodeSize))
            throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        _dispatchIssue = Sh4CompilationConstants.IssueAt(_key.Pc);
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
            _dispatchIssue = _block.InstructionTimingBefore[completed.GuestOffset].IssueState;
            _b.AddDependency(new(Sh4CompilationConstants.ContinuationCodeSpace, _recipe, 1, _recipe));
            _hasCheckpoint = true;
            _checkpointPc = unchecked(_block.VirtualAddress + (uint)(completed.DelaySlot
                ? completed.GuestOffset - sizeof(ushort) : completed.GuestOffset));
            _operationIndex = index;
            if (CompleteResumedOperation(completed, kind)) return FinishRegion();
            firstOperation = index + 1;
        }
        else
        {
            foreach (var dependency in dependencies) _b.AddDependency(dependency);
            LimitToSlice();
            Checkpoint(_block.VirtualAddress, 0);
            StoreState(Sh4CompilationConstants.InstructionPointOffset, Constant((ulong)_block.VirtualAddress));
            if (!_block.ReadOnly && !rawCode.IsEmpty) CheckCapturedCode(codeAddress, rawCode);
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
                // A folded operand may no longer have an IR operation of its own.
                // A control change must restart at the next guest instruction,
                // before that operand, never in the middle of a delayed branch.
                int nextOffset = previousOffset + sizeof(ushort);
                int boundary = op.DelaySlot ? op.GuestOffset - sizeof(ushort) : op.GuestOffset;
                if (_controlCheckRequired && previousOffset >= 0 && nextOffset < boundary)
                {
                    uint nextCycles = InstructionCyclesBefore(nextOffset);
                    StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(_block.GuestCycles - nextCycles));
                    Checkpoint(unchecked(_block.VirtualAddress + (uint)nextOffset), nextCycles);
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
                Guard(NonZero(failed), ContextWord(Sh4ContextLayout.Pc), Dynarec.ExitReason.Stop, _instructionCycles);
                continue;
            }
            if (!(TryEmitInteger(op) || TryEmitCarry(op) || TryEmitComparison(op) ||
                  TryEmitDivision(op) || TryEmitMemory(op) || TryEmitControl(op) ||
                  TryEmitFloating(op) || TryEmitSpecialFloating(op)))
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        }
        PublishIssueState(_block.IssueState);
        StoreState(Sh4CompilationConstants.PrepaidCyclesOffset, U(0));
        Charge(_block.GuestCycles);
        _chargedCycles = _block.GuestCycles;
        FinishGuestBlock();
        return FinishRegion();
    }
}
