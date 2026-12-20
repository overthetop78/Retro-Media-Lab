using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26JitConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static JitApi.Value EqualZero(JitApi.Builder builder, JitApi.Value value)
            => builder.Binary(JitApi.IrOp.Equal, value, builder.Constant(0u), JitApi.IrType.I32);

        private static JitApi.Value BusUser(JitApi.Builder builder)
            => builder.Binary(JitApi.IrOp.Equal,
                builder.Binary(JitApi.IrOp.And,
                    builder.LoadState(Arm26JitConstants.StatusOffset, JitApi.IrType.I32),
                    builder.Constant(Arm26Constants.ModeMask), JitApi.IrType.I32),
                builder.Constant((uint)Arm26Mode.User), JitApi.IrType.I32);

        private static void GuardFault(JitApi.Builder builder,
            JitApi.Value condition, uint kind, uint cycles)
        {
            builder.StoreState(Arm26JitConstants.FaultOffset, builder.Constant(kind));
            builder.Guard(condition, LoadDestination(builder), JitApi.Exit.Fault, cycles);
        }

        private static void GuardAddress(JitApi.Builder builder, JitApi.Value address, uint cycles)
        {
            JitApi.Value outside = builder.Binary(JitApi.IrOp.And, address,
                builder.Constant(~Arm26Constants.AddressByteMask), JitApi.IrType.I32);
            JitApi.Value invalid = builder.Binary(JitApi.IrOp.Xor,
                EqualZero(builder, outside), builder.Constant(1u), JitApi.IrType.I32);
            GuardFault(builder, invalid, Arm26JitConstants.AddressFault, cycles);
        }

        private static JitApi.Value ReadSuccess(JitApi.Builder builder, JitApi.Value encoded)
            => builder.Unary(JitApi.IrOp.Truncate,
                builder.Binary(JitApi.IrOp.ShiftRight, encoded,
                    builder.Constant((uint)Arm26Constants.WordBits), JitApi.IrType.I64), JitApi.IrType.I32);

        private static JitApi.Value RotateLoadedWord(JitApi.Builder builder, JitApi.Value value, JitApi.Value address)
        {
            JitApi.Value shift = builder.Binary(JitApi.IrOp.Multiply,
                builder.Binary(JitApi.IrOp.And, address,
                    builder.Constant(Arm26Constants.WordAlignmentMask), JitApi.IrType.I32),
                builder.Constant((uint)Arm26Constants.ByteBits), JitApi.IrType.I32);
            return builder.Binary(JitApi.IrOp.RotateRight, value, shift, JitApi.IrType.I32);
        }

        private static void EmitSingleTransfer(JitApi.Builder builder,
            uint instruction, ref uint prefix)
        {
            uint baseRegister = (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask;
            uint destination = (instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask;
            bool preIndex = (instruction & Arm26Constants.PreIndex) != 0;
            bool writeBack = !preIndex || (instruction & Arm26Constants.WriteBack) != 0;
            bool octet = (instruction & Arm26Constants.ByteTransfer) != 0;
            bool load = (instruction & Arm26Constants.Load) != 0;
            JitApi.Value user = !preIndex && (instruction & Arm26Constants.WriteBack) != 0
                ? builder.Constant(1u) : BusUser(builder);
            JitApi.Value offset;
            if ((instruction & Arm26Constants.ImmediateOperand) == 0)
            {
                offset = builder.Constant(instruction & Arm26Constants.TransferOffsetMask);
            }
            else
            {
                JitApi.Value status = builder.LoadState(Arm26JitConstants.StatusOffset, JitApi.IrType.I32);
                offset = Arm26Ir.ShiftImmediate(builder,
                    Operand(builder, instruction & Arm26Constants.RegisterMask),
                    (ArmShiftType)((instruction >> Arm26Constants.ShiftTypeShift) & Arm26Constants.ShiftTypeMask),
                    (int)((instruction >> Arm26Constants.ImmediateShiftShift) & Arm26Constants.ImmediateShiftMask),
                    Carry(builder, status), flags: false).Result;
            }
            JitApi.Value original = Operand(builder, baseRegister, includeStatus: false);
            JitApi.Value updated = builder.Binary((instruction & Arm26Constants.AddOffset) != 0
                ? JitApi.IrOp.Add : JitApi.IrOp.Subtract, original, offset, JitApi.IrType.I32);
            JitApi.Value address = preIndex ? updated : original;
            GuardAddress(builder, address, prefix);
            JitApi.Value value;
            if (load)
            {
                JitApi.Value encoded = builder.Call(Arm26JitConstants.ReadBusHelper, JitApi.IrType.I64,
                    [address, builder.Constant(0u), user, builder.Constant(octet ? 1u : 0u)],
                    cyclesBeforeCall: 1);
                GuardFault(builder, EqualZero(builder, ReadSuccess(builder, encoded)),
                    Arm26JitConstants.DataFault, prefix);
                value = builder.Unary(JitApi.IrOp.Truncate, encoded, JitApi.IrType.I32);
                if (!octet)
                    value = RotateLoadedWord(builder, value, address);
            }
            else
            {
                value = Operand(builder, destination, pcOffset: Arm26Constants.StoredPcOffset);
                JitApi.Value success = builder.Call(Arm26JitConstants.WriteBusHelper, JitApi.IrType.I32,
                    [address, value, builder.Constant(0u), user, builder.Constant(octet ? 1u : 0u)],
                    cyclesBeforeCall: 1);
                GuardFault(builder, EqualZero(builder, success), Arm26JitConstants.DataFault, prefix);
            }
            if (writeBack && baseRegister != Arm26Constants.ProgramCounter)
                builder.StoreState(checked((int)baseRegister * Arm26Constants.WordBytes), updated);
            if (!load)
                return;
            builder.Call(Arm26JitConstants.MergeCycleHelper, null, [], cyclesBeforeCall: 1);
            prefix = checked(prefix + 1);
            if (destination == Arm26Constants.ProgramCounter)
                builder.Call(Arm26JitConstants.ProgramCounterHelper, null,
                    [value, builder.Constant(0u)], cyclesBeforeCall: 2);
            else
                builder.StoreState(checked((int)destination * Arm26Constants.WordBytes), value);
        }
    }
}
