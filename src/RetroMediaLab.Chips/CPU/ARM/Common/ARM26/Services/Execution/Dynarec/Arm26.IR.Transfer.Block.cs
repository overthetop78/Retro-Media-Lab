using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26JitConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static JitApi.Value IsUserPhysicalBank(JitApi.Builder builder, int register)
        {
            if (register < Arm26Constants.FiqFirstBankedRegister)
                return builder.Constant(1u);
            JitApi.Value mode = builder.Binary(JitApi.IrOp.And,
                builder.LoadState(Arm26JitConstants.StatusOffset, JitApi.IrType.I32),
                builder.Constant(Arm26Constants.ModeMask), JitApi.IrType.I32);
            if (register >= Arm26Constants.StackRegister)
                return builder.Binary(JitApi.IrOp.Equal, mode,
                    builder.Constant((uint)Arm26Mode.User), JitApi.IrType.I32);
            return builder.Binary(JitApi.IrOp.Xor,
                builder.Binary(JitApi.IrOp.Equal, mode,
                    builder.Constant((uint)Arm26Mode.Fiq), JitApi.IrType.I32),
                builder.Constant(1u), JitApi.IrType.I32);
        }

        private static void EmitBlockTransfer(JitApi.Builder builder,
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
            JitApi.Value original = Operand(builder, baseRegister, includeStatus: false);
            JitApi.Value updated = builder.Binary(increment ? JitApi.IrOp.Add : JitApi.IrOp.Subtract,
                original, builder.Constant(span), JitApi.IrType.I32);
            JitApi.Value address = increment
                ? builder.Binary(JitApi.IrOp.Add, original,
                    builder.Constant(preIndex ? (uint)Arm26Constants.WordBytes : 0u), JitApi.IrType.I32)
                : builder.Binary(JitApi.IrOp.Add,
                    builder.Binary(JitApi.IrOp.Subtract, original, builder.Constant(span), JitApi.IrType.I32),
                    builder.Constant(preIndex ? 0u : (uint)Arm26Constants.WordBytes), JitApi.IrType.I32);
            JitApi.Value outside = builder.Binary(JitApi.IrOp.And, address,
                builder.Constant(~Arm26Constants.AddressByteMask), JitApi.IrType.I32);
            JitApi.Value invalid = builder.Binary(JitApi.IrOp.Xor,
                EqualZero(builder, outside), builder.Constant(1u), JitApi.IrType.I32);
            if (writeBack && baseRegister != Arm26Constants.ProgramCounter)
                builder.StoreState(checked((int)baseRegister * Arm26Constants.WordBytes),
                    builder.Choose(invalid, updated, original));
            GuardFault(builder, invalid, Arm26JitConstants.AddressFault, prefix);

            JitApi.Value user = BusUser(builder);
            JitApi.Value aborted = builder.Constant(0u);
            JitApi.Value loadedBase = builder.Constant(0u);
            JitApi.Value loadedPc = builder.Constant(0u);
            bool sequential = false;
            for (uint remaining = list; remaining != 0; remaining &= remaining - 1u)
            {
                int register = BitOperations.TrailingZeroCount(remaining);
                JitApi.Value busAddress = builder.Binary(JitApi.IrOp.And, address,
                    builder.Constant(Arm26Constants.AddressByteMask), JitApi.IrType.I32);
                JitApi.Value sameBank = userRegisters
                    ? IsUserPhysicalBank(builder, register) : builder.Constant(1u);
                if (load)
                {
                    JitApi.Value encoded = builder.Call(Arm26JitConstants.ReadBusHelper, JitApi.IrType.I64,
                        [busAddress, builder.Constant(sequential ? 1u : 0u), user, builder.Constant(0u)],
                        cyclesBeforeCall: 1);
                    aborted = builder.Binary(JitApi.IrOp.Or, aborted,
                        EqualZero(builder, ReadSuccess(builder, encoded)), JitApi.IrType.I32);
                    JitApi.Value accept = EqualZero(builder, aborted);
                    JitApi.Value value = builder.Unary(JitApi.IrOp.Truncate, encoded, JitApi.IrType.I32);
                    if (register == Arm26Constants.ProgramCounter)
                    {
                        loadedPc = builder.Choose(accept, value, loadedPc);
                    }
                    else if (userRegisters)
                    {
                        JitApi.Value old = builder.Call(Arm26JitConstants.ReadUserRegisterHelper, JitApi.IrType.I32,
                            [builder.Constant((uint)register)], cyclesBeforeCall: 1);
                        builder.Call(Arm26JitConstants.WriteUserRegisterHelper, null,
                            [builder.Constant((uint)register), builder.Choose(accept, value, old)],
                            cyclesBeforeCall: 1);
                    }
                    else
                    {
                        int offset = register * Arm26Constants.WordBytes;
                        builder.StoreState(offset,
                            builder.Choose(accept, value, builder.LoadState(offset, JitApi.IrType.I32)));
                    }
                    if (register == baseRegister)
                        loadedBase = builder.Binary(JitApi.IrOp.Or, loadedBase,
                            builder.Binary(JitApi.IrOp.And, accept, sameBank, JitApi.IrType.I32), JitApi.IrType.I32);
                }
                else
                {
                    JitApi.Value value = userRegisters
                        ? builder.Call(Arm26JitConstants.ReadUserRegisterHelper, JitApi.IrType.I32,
                            [builder.Constant((uint)register)], cyclesBeforeCall: 1)
                        : Operand(builder, (uint)register, pcOffset: Arm26Constants.StoredPcOffset);
                    if (register == baseRegister && writeBack && sequential)
                        value = builder.Choose(sameBank, updated, value);
                    JitApi.Value success = builder.Call(Arm26JitConstants.WriteBusHelper, JitApi.IrType.I32,
                        [busAddress, value, builder.Constant(sequential ? 1u : 0u), user, builder.Constant(0u)],
                        cyclesBeforeCall: 1);
                    aborted = builder.Binary(JitApi.IrOp.Or, aborted,
                        EqualZero(builder, success), JitApi.IrType.I32);
                }
                sequential = true;
                address = builder.Binary(JitApi.IrOp.Add, address,
                    builder.Constant((uint)Arm26Constants.WordBytes), JitApi.IrType.I32);
            }
            if (baseRegister != Arm26Constants.ProgramCounter)
            {
                int offset = checked((int)baseRegister * Arm26Constants.WordBytes);
                JitApi.Value successValue = builder.LoadState(offset, JitApi.IrType.I32);
                if (writeBack)
                    successValue = builder.Choose(EqualZero(builder, loadedBase), updated, successValue);
                builder.StoreState(offset, builder.Choose(aborted,
                    writeBack ? updated : original, successValue));
            }
            if (load)
            {
                builder.Call(Arm26JitConstants.MergeCycleHelper, null, [], cyclesBeforeCall: 1);
                prefix = checked(prefix + 1);
            }
            GuardFault(builder, aborted, Arm26JitConstants.DataFault, prefix);
            if (load && hasPc)
                builder.Call(Arm26JitConstants.ProgramCounterHelper, null,
                    [loadedPc, builder.Constant(restoreStatus ? 1u : 0u)], cyclesBeforeCall: 2);
        }
    }
}
