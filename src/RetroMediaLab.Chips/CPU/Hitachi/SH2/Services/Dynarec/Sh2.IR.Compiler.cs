using System.Buffers.Binary;
using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2JitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    internal DynarecApi.IrBlock Compile()
    {
        if (!(TryEmitArithmetic() || TryEmitLogical() || TryEmitTransfers() || TryEmitBranches() || TryEmitSystem()))
            throw new InvalidOperationException(Sh2JitConstants.StateError);
        Span<byte> opcode = stackalloc byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16LittleEndian(opcode, _opcode);
        DynarecApi.Destination destination = Destination();
        return _b.Finish(new DynarecApi.Terminal(U(1), destination, destination, 0, DynarecApi.Exit.Stopped), opcode, []);
    }
}
