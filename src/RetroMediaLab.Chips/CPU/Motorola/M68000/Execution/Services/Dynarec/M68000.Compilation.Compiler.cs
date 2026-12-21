using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        internal Dynarec.IrRegion Compile()
        {
            if (_key.MemoryView != 0 || _key.Continuation != 0 ||
                (M68000NativeConstants.Point)(uint)(_key.Mode & byte.MaxValue) != M68000NativeConstants.Point.Execute)
                throw new InvalidOperationException(M68000NativeConstants.StateError);

            bool emitted = TryEmitTransfer()
                || TryEmitArithmetic()
                || TryEmitLogical()
                || TryEmitUnary()
                || TryEmitBits()
                || TryEmitStatus()
                || TryEmitSystem()
                || TryEmitControl()
                || TryEmitMultiplyDivide()
                || TryEmitDecimal()
                || TryEmitMultiple()
                || TryEmitMemoryShift()
                || TryEmitRegisterShift();
            if (!emitted) throw new InvalidOperationException(M68000NativeConstants.StateError);

            // Refresh the continuation key only after the actual instruction effects.
            Scratch(M68000NativeConstants.Temporary.Point, Const((uint)M68000NativeConstants.Point.Complete));
            ulong completeMode = (_key.Mode & ~(ulong)byte.MaxValue) |
                (uint)M68000NativeConstants.Point.Complete;
            Store(M68000NativeConstants.ModeOffset, _b.Constant(Dynarec.DataType.I64, completeMode));
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: M68000NativeConstants.BodyBudget);
            _b.Exit(Dynarec.ExitReason.Stop, CurrentDestination());
            _b.AddDependency(new(M68000NativeConstants.CodeSpace, _key.Pc, sizeof(ushort), _opcode));
            return _b.Finish(_entry);
        }
    }
}