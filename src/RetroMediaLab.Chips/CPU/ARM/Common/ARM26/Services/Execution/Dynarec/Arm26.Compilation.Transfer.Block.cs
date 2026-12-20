using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private Dynarec.Value IsUserPhysicalBank(Dynarec.RegionBuilder builder, int register)
        {
            if (register < Arm26Constants.FiqFirstBankedRegister)
                return Arm26Compilation.Constant(builder, 1u);
            Dynarec.Value mode = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And,
                LoadState(builder, Arm26CompilationConstants.StatusOffset, Dynarec.DataType.I32),
                Arm26Compilation.Constant(builder, Arm26Constants.ModeMask), Dynarec.DataType.I32);
            if (register >= Arm26Constants.StackRegister)
                return Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal, mode,
                    Arm26Compilation.Constant(builder, (uint)Arm26Mode.User), Dynarec.DataType.I32);
            return Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Xor,
                Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal, mode,
                    Arm26Compilation.Constant(builder, (uint)Arm26Mode.Fiq), Dynarec.DataType.I32),
                Arm26Compilation.Constant(builder, 1u), Dynarec.DataType.I32);
        }

        private void EmitBlockTransfer(Dynarec.RegionBuilder builder,
            uint instruction, ref uint prefix)
        {
            uint list = instruction & Arm26Constants.RegisterListMask;
            uint span = checked((uint)((list == 0 ? Arm26Constants.RegisterCount : BitOperations.PopCount(list)) * Arm26Constants.WordBytes));
            if (list == 0) list = Arm26Constants.EmptyRegisterList;
            uint baseRegister = (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask;
            bool increment = (instruction & Arm26Constants.AddOffset) != 0;
            bool preIndex = (instruction & Arm26Constants.PreIndex) != 0;
            bool writeBack = (instruction & Arm26Constants.WriteBack) != 0;
            bool load = (instruction & Arm26Constants.Load) != 0;
            bool restoreStatus = (instruction & Arm26Constants.BlockStatusTransfer) != 0;
            bool hasPc = (list & Arm26Constants.EmptyRegisterList) != 0;
            bool userRegisters = restoreStatus && (!load || !hasPc);
            Dynarec.Value original = Operand(builder, baseRegister, includeStatus: false);
            Dynarec.Value updated = Arm26Compilation.EmitBinary(builder, increment ? Dynarec.IrOp.Add : Dynarec.IrOp.Subtract,
                original, Arm26Compilation.Constant(builder, span), Dynarec.DataType.I32);
            Dynarec.Value address = increment
                ? Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Add, original,
                    Arm26Compilation.Constant(builder, preIndex ? (uint)Arm26Constants.WordBytes : 0u), Dynarec.DataType.I32)
                : Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Add,
                    Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Subtract, original, Arm26Compilation.Constant(builder, span), Dynarec.DataType.I32),
                    Arm26Compilation.Constant(builder, preIndex ? 0u : (uint)Arm26Constants.WordBytes), Dynarec.DataType.I32);
            Dynarec.Value outside = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, address,
                Arm26Compilation.Constant(builder, ~Arm26Constants.AddressByteMask), Dynarec.DataType.I32);
            Dynarec.Value invalid = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Xor,
                EqualZero(builder, outside), Arm26Compilation.Constant(builder, 1u), Dynarec.DataType.I32);
            if (writeBack && baseRegister != Arm26Constants.ProgramCounter)
                StoreState(builder, checked((int)baseRegister * Arm26Constants.WordBytes),
                    Arm26Compilation.Select(builder, invalid, updated, original));
            GuardFault(builder, invalid, Arm26CompilationConstants.AddressFault, prefix);

            Dynarec.Value user = BusUser(builder);
            Dynarec.Value aborted = Arm26Compilation.Constant(builder, 0u);
            Dynarec.Value loadedBase = Arm26Compilation.Constant(builder, 0u);
            Dynarec.Value loadedPc = Arm26Compilation.Constant(builder, 0u);
            bool sequential = false;
            for (uint remaining = list; remaining != 0; remaining &= remaining - 1u)
            {
                int register = BitOperations.TrailingZeroCount(remaining);
                Dynarec.Value busAddress = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, address,
                    Arm26Compilation.Constant(builder, Arm26Constants.AddressByteMask), Dynarec.DataType.I32);
                Dynarec.Value sameBank = userRegisters
                    ? IsUserPhysicalBank(builder, register) : Arm26Compilation.Constant(builder, 1u);
                if (load)
                {
                    Dynarec.Value encoded = CallService(builder, Arm26CompilationConstants.ReadBusHelper, Dynarec.DataType.I64,
                        [busAddress, Arm26Compilation.Constant(builder, sequential ? 1u : 0u), user, Arm26Compilation.Constant(builder, 0u)]);
                    aborted = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Or, aborted,
                        EqualZero(builder, ReadSuccess(builder, encoded)), Dynarec.DataType.I32);
                    Dynarec.Value accept = EqualZero(builder, aborted);
                    Dynarec.Value value = Arm26Compilation.EmitUnary(builder, Dynarec.IrOp.Truncate, encoded, Dynarec.DataType.I32);
                    if (register == Arm26Constants.ProgramCounter)
                    {
                        loadedPc = Arm26Compilation.Select(builder, accept, value, loadedPc);
                    }
                    else if (userRegisters)
                    {
                        Dynarec.Value old = CallService(builder, Arm26CompilationConstants.ReadUserRegisterHelper, Dynarec.DataType.I32,
                            [Arm26Compilation.Constant(builder, (uint)register)]);
                        CallService(builder, Arm26CompilationConstants.WriteUserRegisterHelper, null,
                            [Arm26Compilation.Constant(builder, (uint)register), Arm26Compilation.Select(builder, accept, value, old)]);
                    }
                    else
                    {
                        int offset = register * Arm26Constants.WordBytes;
                        StoreState(builder, offset,
                            Arm26Compilation.Select(builder, accept, value, LoadState(builder, offset, Dynarec.DataType.I32)));
                    }
                    if (register == baseRegister)
                        loadedBase = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Or, loadedBase,
                            Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, accept, sameBank, Dynarec.DataType.I32), Dynarec.DataType.I32);
                }
                else
                {
                    Dynarec.Value value = userRegisters
                        ? CallService(builder, Arm26CompilationConstants.ReadUserRegisterHelper, Dynarec.DataType.I32,
                            [Arm26Compilation.Constant(builder, (uint)register)])
                        : Operand(builder, (uint)register, pcOffset: Arm26Constants.StoredPcOffset);
                    if (register == baseRegister && writeBack && sequential)
                        value = Arm26Compilation.Select(builder, sameBank, updated, value);
                    Dynarec.Value success = CallService(builder, Arm26CompilationConstants.WriteBusHelper, Dynarec.DataType.I32,
                        [busAddress, value, Arm26Compilation.Constant(builder, sequential ? 1u : 0u), user, Arm26Compilation.Constant(builder, 0u)]);
                    aborted = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Or, aborted,
                        EqualZero(builder, success), Dynarec.DataType.I32);
                }
                sequential = true;
                address = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Add, address,
                    Arm26Compilation.Constant(builder, (uint)Arm26Constants.WordBytes), Dynarec.DataType.I32);
            }
            if (baseRegister != Arm26Constants.ProgramCounter)
            {
                int offset = checked((int)baseRegister * Arm26Constants.WordBytes);
                Dynarec.Value successValue = LoadState(builder, offset, Dynarec.DataType.I32);
                if (writeBack)
                    successValue = Arm26Compilation.Select(builder, EqualZero(builder, loadedBase), updated, successValue);
                StoreState(builder, offset, Arm26Compilation.Select(builder, aborted,
                    writeBack ? updated : original, successValue));
            }
            if (load)
            {
                CallService(builder, Arm26CompilationConstants.MergeCycleHelper, null, []);
                prefix = checked(prefix + 1);
            }
            GuardFault(builder, aborted, Arm26CompilationConstants.DataFault, prefix);
            if (load && hasPc)
                CallService(builder, Arm26CompilationConstants.ProgramCounterHelper, null,
                    [loadedPc, Arm26Compilation.Constant(builder, restoreStatus ? 1u : 0u)]);
        }
    }
}
