using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        internal J.IrBlock Compile()
        {
            _b.Checkpoint(_key.Pc, 0);
            switch ((N.Point)(byte)_key.Mode)
            {
                case N.Point.DecodeBase: EmitBase(); break;
                case N.Point.DecodeEd: EmitEd(); break;
                case N.Point.DecodeCb: EmitCb(); break;
                case N.Point.DecodeIndexedCb: EmitIndexedCb(); break;
                case N.Point.BusCompleted: EmitBusCompleted(); break;
                case N.Point.InternalCompleted: EmitInternalCompleted(); break;
                default: throw new InvalidOperationException(N.StateError);
            }
            Call(N.Helper.Finish);
            J.Value pc = _b.Unary(J.IrOp.ZeroExtend, Load(N.Word.PC), J.IrType.I64);
            J.Value mode = _b.LoadState(N.ModeOffset, J.IrType.I64);
            J.Value variant = _b.LoadState(N.VariantOffset, J.IrType.I64);
            var destination = new J.Destination(pc, mode, variant);
            Span<byte> identity = stackalloc byte[3 * sizeof(ulong)];
            BinaryPrimitives.WriteUInt64LittleEndian(identity, _key.Pc);
            BinaryPrimitives.WriteUInt64LittleEndian(identity[sizeof(ulong)..], _key.Mode);
            BinaryPrimitives.WriteUInt64LittleEndian(identity[(2 * sizeof(ulong))..], _key.Variant);
            return _b.Finish(new J.Terminal(J.Value.None, destination, destination,
                0, J.Exit.Stopped), identity, []);
        }
    }
}
