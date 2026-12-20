using System.Buffers.Binary;
using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2GenericJitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        internal DynarecApi.IrBlock Compile()
        {
            if (!(TryEmitArithmetic() || TryEmitLogical() || TryEmitTransfers() || TryEmitControlTransfers() || TryEmitControl()))
                throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
            Span<byte> opcode = stackalloc byte[sizeof(ushort)];
            BinaryPrimitives.WriteUInt16BigEndian(opcode, _opcode);
            DynarecApi.Destination destination = Destination();
            return _b.Finish(new DynarecApi.Terminal(U(1), destination, destination, 0, DynarecApi.Exit.Stopped), opcode, []);
        }
    }
}
