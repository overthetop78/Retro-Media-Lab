using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7JitConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        internal J.IrBlock Compile()
        {
            Charge(N.BaseCycles);
            _b.BeginIf(Condition());
            if (!(TryEmitStatus() || TryEmitSwap() || TryEmitMultiply() ||
                  TryEmitSignedTransfer() || TryEmitSingleTransfer() ||
                  TryEmitMultipleTransfer() || TryEmitControl() || TryEmitData()))
            {
                Call(N.Helper.Undefined, U(_opcode));
                Complete();
            }
            _b.EndIf();
            Complete();
            Span<byte> opcode = stackalloc byte[sizeof(uint)];
            BinaryPrimitives.WriteUInt32LittleEndian(opcode, _opcode);
            J.Destination destination = Destination();
            return _b.Finish(
                new J.Terminal(U(1), destination, destination, 0, J.Exit.Stopped),
                opcode, []);
        }
    }
}
