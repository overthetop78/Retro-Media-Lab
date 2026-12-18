using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        internal J.IrBlock Compile()
        {
            if (!(TryEmitArithmetic() || TryEmitLogical() || TryEmitTransfers() || TryEmitControlTransfers() || TryEmitControl()))
                throw new InvalidOperationException(N.StateError);
            Span<byte> opcode = stackalloc byte[sizeof(ushort)];
            BinaryPrimitives.WriteUInt16BigEndian(opcode, _opcode);
            J.Destination destination = Destination();
            return _b.Finish(new J.Terminal(U(1), destination, destination, 0, J.Exit.Stopped), opcode, []);
        }
    }
}
