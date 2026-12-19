using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private uint _callbackCycleOffset;
    private uint _instructionCycles;

    private uint InstructionCyclesBefore(int guestOffset)
    {
        uint cycles = _block.InstructionCyclesBefore[guestOffset];
        return (uint)MathF.Round(cycles * N.NominalClockMegahertz /
            Math.Max(1f, _block.TimingClockMegahertz), MidpointRounding.AwayFromZero);
    }

    internal J.IrBlock Compile(ReadOnlySpan<byte> snapshot, ReadOnlySpan<J.Dependency> dependencies,
        uint codeAddress, ReadOnlySpan<byte> rawCode)
    {
        if (_block.GuestCycles == 0 || snapshot.IsEmpty ||
            (!rawCode.IsEmpty && rawCode.Length != _block.GuestCodeSize))
            throw new InvalidOperationException(N.StateError);
        _b.Checkpoint(_key.Pc, 0);
        _b.StoreState(N.InstructionPointOffset, _b.Constant(_key.Pc));
        if (!rawCode.IsEmpty) CheckCapturedCode(codeAddress, rawCode);
        ContextWord(Sh4ContextLayout.CycleCounter,
            Sub(ContextWord(Sh4ContextLayout.CycleCounter), U(_block.GuestCycles)));
        _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles));
        int previousOffset = -1;
        uint checkpointCycles = 0;
        foreach (Sh4ShilOpcode op in _block.Opcodes)
        {
            uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
            if (previousOffset != op.GuestOffset)
            {
                if (op.DelaySlot && previousOffset != op.GuestOffset - sizeof(ushort))
                {
                    int branchOffset = op.GuestOffset - sizeof(ushort);
                    checkpointCycles = InstructionCyclesBefore(branchOffset);
                    uint branchPc = unchecked(_block.VirtualAddress + (uint)branchOffset);
                    _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles - checkpointCycles));
                    _b.Checkpoint(branchPc, checkpointCycles);
                }
                uint before = InstructionCyclesBefore(op.GuestOffset);
                _instructionCycles = before;
                _b.StoreState(N.InstructionPointOffset,
                    _b.Constant((ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL)));
                if (!op.DelaySlot)
                {
                    _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles - before));
                    _b.Checkpoint(pc, before);
                    checkpointCycles = before;
                }
                _callbackCycleOffset = before - checkpointCycles;
                previousOffset = op.GuestOffset;
            }
            if (TryEmitTypedFloating(op)) continue;
            if (op.Operation == shop_ifb)
            {
                if (op.Source1.Immediate != 0)
                    ContextWord(Sh4ContextLayout.Pc, U(op.Source2.Immediate));
                J.Value failed = CallValue(N.Helper.Fallback, J.IrType.I32,
                    U(op.Source3.Immediate), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
                _b.Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), J.Exit.Stopped, _instructionCycles);
                continue;
            }
            if (!(TryEmitInteger(op) || TryEmitCarry(op) || TryEmitComparison(op) ||
                  TryEmitDivision(op) || TryEmitMemory(op) || TryEmitControl(op) ||
                  TryEmitFloating(op) || TryEmitSpecialFloating(op)))
                throw new InvalidOperationException(N.StateError);
        }
        _b.StoreState(N.PrepaidCyclesOffset, U(0));
        _callbackCycleOffset = _block.GuestCycles - checkpointCycles;
        J.Destination next = FinishGuestBlock();
        J.Value mmu = _b.Binary(J.IrOp.And,
            _b.LoadState(N.KeyModeOffset, J.IrType.I64), _b.Constant(N.MmuMode), J.IrType.I64);
        J.Value translated = _b.Binary(J.IrOp.LessUnsigned, _b.Constant(0UL), mmu, J.IrType.I32);
        _b.Guard(translated, next, J.Exit.Stopped, _block.GuestCycles);
        return _b.Finish(
            new J.Terminal(J.Value.None, next, next, _block.GuestCycles, J.Exit.Dispatch),
            snapshot, dependencies);
    }
}
