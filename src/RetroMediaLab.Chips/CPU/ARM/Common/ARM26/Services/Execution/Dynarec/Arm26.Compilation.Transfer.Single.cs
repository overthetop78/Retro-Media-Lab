using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private Dynarec.Value EqualZero(Dynarec.RegionBuilder builder, Dynarec.Value value)
            => Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal, value, Arm26Compilation.Constant(builder, 0u), Dynarec.DataType.I32);

        private Dynarec.Value BusUser(Dynarec.RegionBuilder builder)
            => Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal,
                Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And,
                    LoadState(builder, Arm26CompilationConstants.StatusOffset, Dynarec.DataType.I32),
                    Arm26Compilation.Constant(builder, Arm26Constants.ModeMask), Dynarec.DataType.I32),
                Arm26Compilation.Constant(builder, (uint)Arm26Mode.User), Dynarec.DataType.I32);

        private void GuardFault(Dynarec.RegionBuilder builder,
            Dynarec.Value condition, uint kind, uint cycles)
        {
            StoreState(builder, Arm26CompilationConstants.FaultOffset, Arm26Compilation.Constant(builder, kind));
            ExitWhen(builder, condition, LoadDestination(builder), Dynarec.ExitReason.Service);
        }

        private void GuardAddress(Dynarec.RegionBuilder builder, Dynarec.Value address, uint cycles)
        {
            Dynarec.Value outside = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, address,
                Arm26Compilation.Constant(builder, ~Arm26Constants.AddressByteMask), Dynarec.DataType.I32);
            Dynarec.Value invalid = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Xor,
                EqualZero(builder, outside), Arm26Compilation.Constant(builder, 1u), Dynarec.DataType.I32);
            GuardFault(builder, invalid, Arm26CompilationConstants.AddressFault, cycles);
        }

        private Dynarec.Value ReadSuccess(Dynarec.RegionBuilder builder, Dynarec.Value encoded)
            => Arm26Compilation.EmitUnary(builder, Dynarec.IrOp.Truncate,
                Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.ShiftRight, encoded,
                    Arm26Compilation.Constant(builder, (uint)Arm26Constants.WordBits), Dynarec.DataType.I64), Dynarec.DataType.I32);

        private Dynarec.Value RotateLoadedWord(Dynarec.RegionBuilder builder, Dynarec.Value value, Dynarec.Value address)
        {
            Dynarec.Value shift = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Multiply,
                Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, address,
                    Arm26Compilation.Constant(builder, Arm26Constants.WordAlignmentMask), Dynarec.DataType.I32),
                Arm26Compilation.Constant(builder, (uint)Arm26Constants.ByteBits), Dynarec.DataType.I32);
            return Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.RotateRight, value, shift, Dynarec.DataType.I32);
        }

        private void EmitSingleTransfer(Dynarec.RegionBuilder builder,
            uint instruction, ref uint prefix)
        {
            uint baseRegister = (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask;
            uint destination = (instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask;
            bool preIndex = (instruction & Arm26Constants.PreIndex) != 0;
            bool writeBack = !preIndex || (instruction & Arm26Constants.WriteBack) != 0;
            bool octet = (instruction & Arm26Constants.ByteTransfer) != 0;
            bool load = (instruction & Arm26Constants.Load) != 0;
            Dynarec.Value user = !preIndex && (instruction & Arm26Constants.WriteBack) != 0
                ? Arm26Compilation.Constant(builder, 1u) : BusUser(builder);
            Dynarec.Value offset;
            if ((instruction & Arm26Constants.ImmediateOperand) == 0)
            {
                offset = Arm26Compilation.Constant(builder, instruction & Arm26Constants.TransferOffsetMask);
            }
            else
            {
                Dynarec.Value status = LoadState(builder, Arm26CompilationConstants.StatusOffset, Dynarec.DataType.I32);
                offset = Arm26Compilation.ShiftImmediate(builder,
                    Operand(builder, instruction & Arm26Constants.RegisterMask),
                    (ArmShiftType)((instruction >> Arm26Constants.ShiftTypeShift) & Arm26Constants.ShiftTypeMask),
                    (int)((instruction >> Arm26Constants.ImmediateShiftShift) & Arm26Constants.ImmediateShiftMask),
                    Carry(builder, status), flags: false).Result;
            }
            Dynarec.Value original = Operand(builder, baseRegister, includeStatus: false);
            Dynarec.Value updated = Arm26Compilation.EmitBinary(builder, (instruction & Arm26Constants.AddOffset) != 0
                ? Dynarec.IrOp.Add : Dynarec.IrOp.Subtract, original, offset, Dynarec.DataType.I32);
            Dynarec.Value address = preIndex ? updated : original;
            GuardAddress(builder, address, prefix);
            Dynarec.Value value;
            if (load)
            {
                Dynarec.Value encoded = CallService(builder, Arm26CompilationConstants.ReadBusHelper, Dynarec.DataType.I64,
                    [address, Arm26Compilation.Constant(builder, 0u), user, Arm26Compilation.Constant(builder, octet ? 1u : 0u)]);
                GuardFault(builder, EqualZero(builder, ReadSuccess(builder, encoded)),
                    Arm26CompilationConstants.DataFault, prefix);
                value = Arm26Compilation.EmitUnary(builder, Dynarec.IrOp.Truncate, encoded, Dynarec.DataType.I32);
                if (!octet)
                    value = RotateLoadedWord(builder, value, address);
            }
            else
            {
                value = Operand(builder, destination, pcOffset: Arm26Constants.StoredPcOffset);
                Dynarec.Value success = CallService(builder, Arm26CompilationConstants.WriteBusHelper, Dynarec.DataType.I32,
                    [address, value, Arm26Compilation.Constant(builder, 0u), user, Arm26Compilation.Constant(builder, octet ? 1u : 0u)]);
                GuardFault(builder, EqualZero(builder, success), Arm26CompilationConstants.DataFault, prefix);
            }
            if (writeBack && baseRegister != Arm26Constants.ProgramCounter)
                StoreState(builder, checked((int)baseRegister * Arm26Constants.WordBytes), updated);
            if (!load)
                return;
            CallService(builder, Arm26CompilationConstants.MergeCycleHelper, null, []);
            prefix = checked(prefix + 1);
            if (destination == Arm26Constants.ProgramCounter)
                CallService(builder, Arm26CompilationConstants.ProgramCounterHelper, null,
                    [value, Arm26Compilation.Constant(builder, 0u)]);
            else
                StoreState(builder, checked((int)destination * Arm26Constants.WordBytes), value);
        }
    }
}
