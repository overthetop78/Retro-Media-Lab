using System.Buffers.Binary;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Arm7JitConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7JitConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        internal JitApi.IrBlock Compile()
        {
            Charge(Arm7JitConstants.BaseCycles);
            _b.BeginIf(Condition());
            if (!(TryEmitStatus() || TryEmitSwap() || TryEmitMultiply() ||
                  TryEmitSignedTransfer() || TryEmitSingleTransfer() ||
                  TryEmitMultipleTransfer() || TryEmitControl() || TryEmitData()))
            {
                Call(Arm7JitConstants.Helper.Undefined, U(_opcode));
                Complete();
            }
            _b.EndIf();
            Complete();
            Span<byte> opcode = stackalloc byte[sizeof(uint)];
            BinaryPrimitives.WriteUInt32LittleEndian(opcode, _opcode);
            JitApi.Destination destination = Destination();
            return _b.Finish(
                new JitApi.Terminal(U(1), destination, destination, 0, JitApi.Exit.Stopped),
                opcode, []);
        }
    }
}
