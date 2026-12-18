using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        internal J.IrBlock? Compile()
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
            if (!translated) return null;
            Span<byte> opcode = stackalloc byte[sizeof(ushort)];
            BinaryPrimitives.WriteUInt16LittleEndian(opcode, _opcode);
            J.Destination destination = Destination();
            return _b.Finish(new J.Terminal(U(1), destination, destination, 0, J.Exit.Stopped), opcode, []);
        }
    }
}
