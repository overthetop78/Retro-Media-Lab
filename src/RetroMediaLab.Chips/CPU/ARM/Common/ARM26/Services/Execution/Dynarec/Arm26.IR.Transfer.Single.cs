using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static J.Value EqualZero(J.Builder builder, J.Value value)
            => builder.Binary(J.IrOp.Equal, value, builder.Constant(0u), J.IrType.I32);

        private static J.Value BusUser(J.Builder builder)
            => builder.Binary(J.IrOp.Equal,
                builder.Binary(J.IrOp.And,
                    builder.LoadState(N.StatusOffset, J.IrType.I32),
                    builder.Constant(C.ModeMask), J.IrType.I32),
                builder.Constant((uint)Arm26Mode.User), J.IrType.I32);

        private static void GuardFault(J.Builder builder,
            J.Value condition, uint kind, uint cycles)
        {
            builder.StoreState(N.FaultOffset, builder.Constant(kind));
            builder.Guard(condition, LoadDestination(builder), J.Exit.Fault, cycles);
        }

        private static void GuardAddress(J.Builder builder, J.Value address, uint cycles)
        {
            J.Value outside = builder.Binary(J.IrOp.And, address,
                builder.Constant(~C.AddressByteMask), J.IrType.I32);
            J.Value invalid = builder.Binary(J.IrOp.Xor,
                EqualZero(builder, outside), builder.Constant(1u), J.IrType.I32);
            GuardFault(builder, invalid, N.AddressFault, cycles);
        }

        private static J.Value ReadSuccess(J.Builder builder, J.Value encoded)
            => builder.Unary(J.IrOp.Truncate,
                builder.Binary(J.IrOp.ShiftRight, encoded,
                    builder.Constant((uint)C.WordBits), J.IrType.I64), J.IrType.I32);

        private static J.Value RotateLoadedWord(J.Builder builder, J.Value value, J.Value address)
        {
            J.Value shift = builder.Binary(J.IrOp.Multiply,
                builder.Binary(J.IrOp.And, address,
                    builder.Constant(C.WordAlignmentMask), J.IrType.I32),
                builder.Constant((uint)C.ByteBits), J.IrType.I32);
            return builder.Binary(J.IrOp.RotateRight, value, shift, J.IrType.I32);
        }

        private static void EmitSingleTransfer(J.Builder builder,
            uint instruction, ref uint prefix)
        {
            uint baseRegister = (instruction >> C.BaseRegisterShift) & C.RegisterMask;
            uint destination = (instruction >> C.DestinationRegisterShift) & C.RegisterMask;
            bool preIndex = (instruction & C.PreIndex) != 0;
            bool writeBack = !preIndex || (instruction & C.WriteBack) != 0;
            bool octet = (instruction & C.ByteTransfer) != 0;
            bool load = (instruction & C.Load) != 0;
            J.Value user = !preIndex && (instruction & C.WriteBack) != 0
                ? builder.Constant(1u) : BusUser(builder);
            J.Value offset;
            if ((instruction & C.ImmediateOperand) == 0)
            {
                offset = builder.Constant(instruction & C.TransferOffsetMask);
            }
            else
            {
                J.Value status = builder.LoadState(N.StatusOffset, J.IrType.I32);
                offset = Arm26Ir.ShiftImmediate(builder,
                    Operand(builder, instruction & C.RegisterMask),
                    (ArmShiftType)((instruction >> C.ShiftTypeShift) & C.ShiftTypeMask),
                    (int)((instruction >> C.ImmediateShiftShift) & C.ImmediateShiftMask),
                    Carry(builder, status), flags: false).Result;
            }
            J.Value original = Operand(builder, baseRegister, includeStatus: false);
            J.Value updated = builder.Binary((instruction & C.AddOffset) != 0
                ? J.IrOp.Add : J.IrOp.Subtract, original, offset, J.IrType.I32);
            J.Value address = preIndex ? updated : original;
            GuardAddress(builder, address, prefix);
            J.Value value;
            if (load)
            {
                J.Value encoded = builder.Call(N.ReadBusHelper, J.IrType.I64,
                    [address, builder.Constant(0u), user, builder.Constant(octet ? 1u : 0u)],
                    cyclesBeforeCall: 1);
                GuardFault(builder, EqualZero(builder, ReadSuccess(builder, encoded)),
                    N.DataFault, prefix);
                value = builder.Unary(J.IrOp.Truncate, encoded, J.IrType.I32);
                if (!octet)
                    value = RotateLoadedWord(builder, value, address);
            }
            else
            {
                value = Operand(builder, destination, pcOffset: C.StoredPcOffset);
                J.Value success = builder.Call(N.WriteBusHelper, J.IrType.I32,
                    [address, value, builder.Constant(0u), user, builder.Constant(octet ? 1u : 0u)],
                    cyclesBeforeCall: 1);
                GuardFault(builder, EqualZero(builder, success), N.DataFault, prefix);
            }
            if (writeBack && baseRegister != C.ProgramCounter)
                builder.StoreState(checked((int)baseRegister * C.WordBytes), updated);
            if (!load)
                return;
            builder.Call(N.MergeCycleHelper, null, [], cyclesBeforeCall: 1);
            prefix = checked(prefix + 1);
            if (destination == C.ProgramCounter)
                builder.Call(N.ProgramCounterHelper, null,
                    [value, builder.Constant(0u)], cyclesBeforeCall: 2);
            else
                builder.StoreState(checked((int)destination * C.WordBytes), value);
        }
    }
}
