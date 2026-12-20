using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        internal Dynarec.IrRegion Compile()
        {
            bool translated = TryEmitFaultStub() || TryEmitImmediateStatus() || TryEmitStatusMove()
                || TryEmitStackControl() || TryEmitSystemControl() || TryEmitControlAddress()
                || TryEmitCheck() || TryEmitSwapExtend() || TryEmitMultiple()
                || TryEmitNegateDecimal() || TryEmitDecimalPair() || TryEmitMovep()
                || TryEmitMoveq() || TryEmitMove() || TryEmitImmediate() || TryEmitBits()
                || TryEmitQuickArithmetic() || TryEmitDecrementBranch() || TryEmitSetCondition()
                || TryEmitBranch() || TryEmitExchange() || TryEmitMultiply() || TryEmitDivide()
                || TryEmitArithmetic() || TryEmitLogical() || TryEmitUnary()
                || TryEmitMemoryShift() || TryEmitRegisterShift();
            if (_key.MemoryView != 0 || _key.Continuation != 0 ||
                (C68kCompilationConstants.Point)(uint)(_key.Mode & C68kCompilationConstants.PointMask) != C68kCompilationConstants.Point.Execute)
                throw new InvalidOperationException(C68kCompilationConstants.StateError);
            if (!translated) _b.Exit(Dynarec.ExitReason.Unsupported, Destination(false));
            else if (!_ended) throw new InvalidOperationException(C68kCompilationConstants.StateError);
            _b.AddDependency(new(C68kCompilationConstants.CodeSpace, _key.Pc, sizeof(ushort), _opcode));
            return _b.Finish(_entry);
        }
    }
}