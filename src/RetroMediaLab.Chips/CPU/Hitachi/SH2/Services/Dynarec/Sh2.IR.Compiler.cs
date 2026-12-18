using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    internal J.IrBlock Compile()
    {
        if (!(TryEmitArithmetic() || TryEmitLogical() || TryEmitTransfers() || TryEmitBranches() || TryEmitSystem()))
            throw new InvalidOperationException(N.StateError);
        Span<byte> opcode = stackalloc byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16LittleEndian(opcode, _opcode);
        J.Destination destination = Destination();
        return _b.Finish(new J.Terminal(U(1), destination, destination, 0, J.Exit.Stopped), opcode, []);
    }
}
