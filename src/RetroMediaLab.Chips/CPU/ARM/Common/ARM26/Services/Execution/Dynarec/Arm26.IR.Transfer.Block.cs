using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static J.Value IsUserPhysicalBank(J.Builder builder, int register)
        {
            if (register < C.FiqFirstBankedRegister)
                return builder.Constant(1u);
            J.Value mode = builder.Binary(J.IrOp.And,
                builder.LoadState(N.StatusOffset, J.IrType.I32),
                builder.Constant(C.ModeMask), J.IrType.I32);
            if (register >= C.StackRegister)
                return builder.Binary(J.IrOp.Equal, mode,
                    builder.Constant((uint)Arm26Mode.User), J.IrType.I32);
            return builder.Binary(J.IrOp.Xor,
                builder.Binary(J.IrOp.Equal, mode,
                    builder.Constant((uint)Arm26Mode.Fiq), J.IrType.I32),
                builder.Constant(1u), J.IrType.I32);
        }

        private static void EmitBlockTransfer(J.Builder builder,
            uint instruction, ref uint prefix)
        {
            uint list = instruction & C.RegisterListMask;
            uint span = checked((uint)((list == 0 ? C.RegisterCount : BitOperations.PopCount(list)) * C.WordBytes));
            if (list == 0) list = C.EmptyRegisterList;
            uint baseRegister = (instruction >> C.BaseRegisterShift) & C.RegisterMask;
            bool increment = (instruction & C.AddOffset) != 0;
            bool preIndex = (instruction & C.PreIndex) != 0;
            bool writeBack = (instruction & C.WriteBack) != 0;
            bool load = (instruction & C.Load) != 0;
            bool restoreStatus = (instruction & C.BlockStatusTransfer) != 0;
            bool hasPc = (list & C.EmptyRegisterList) != 0;
            bool userRegisters = restoreStatus && (!load || !hasPc);
            J.Value original = Operand(builder, baseRegister, includeStatus: false);
            J.Value updated = builder.Binary(increment ? J.IrOp.Add : J.IrOp.Subtract,
                original, builder.Constant(span), J.IrType.I32);
            J.Value address = increment
                ? builder.Binary(J.IrOp.Add, original,
                    builder.Constant(preIndex ? (uint)C.WordBytes : 0u), J.IrType.I32)
                : builder.Binary(J.IrOp.Add,
                    builder.Binary(J.IrOp.Subtract, original, builder.Constant(span), J.IrType.I32),
                    builder.Constant(preIndex ? 0u : (uint)C.WordBytes), J.IrType.I32);
            J.Value outside = builder.Binary(J.IrOp.And, address,
                builder.Constant(~C.AddressByteMask), J.IrType.I32);
            J.Value invalid = builder.Binary(J.IrOp.Xor,
                EqualZero(builder, outside), builder.Constant(1u), J.IrType.I32);
            if (writeBack && baseRegister != C.ProgramCounter)
                builder.StoreState(checked((int)baseRegister * C.WordBytes),
                    builder.Choose(invalid, updated, original));
            GuardFault(builder, invalid, N.AddressFault, prefix);

            J.Value user = BusUser(builder);
            J.Value aborted = builder.Constant(0u);
            J.Value loadedBase = builder.Constant(0u);
            J.Value loadedPc = builder.Constant(0u);
            bool sequential = false;
            for (uint remaining = list; remaining != 0; remaining &= remaining - 1u)
            {
                int register = BitOperations.TrailingZeroCount(remaining);
                J.Value busAddress = builder.Binary(J.IrOp.And, address,
                    builder.Constant(C.AddressByteMask), J.IrType.I32);
                J.Value sameBank = userRegisters
                    ? IsUserPhysicalBank(builder, register) : builder.Constant(1u);
                if (load)
                {
                    J.Value encoded = builder.Call(N.ReadBusHelper, J.IrType.I64,
                        [busAddress, builder.Constant(sequential ? 1u : 0u), user, builder.Constant(0u)],
                        cyclesBeforeCall: 1);
                    aborted = builder.Binary(J.IrOp.Or, aborted,
                        EqualZero(builder, ReadSuccess(builder, encoded)), J.IrType.I32);
                    J.Value accept = EqualZero(builder, aborted);
                    J.Value value = builder.Unary(J.IrOp.Truncate, encoded, J.IrType.I32);
                    if (register == C.ProgramCounter)
                    {
                        loadedPc = builder.Choose(accept, value, loadedPc);
                    }
                    else if (userRegisters)
                    {
                        J.Value old = builder.Call(N.ReadUserRegisterHelper, J.IrType.I32,
                            [builder.Constant((uint)register)], cyclesBeforeCall: 1);
                        builder.Call(N.WriteUserRegisterHelper, null,
                            [builder.Constant((uint)register), builder.Choose(accept, value, old)],
                            cyclesBeforeCall: 1);
                    }
                    else
                    {
                        int offset = register * C.WordBytes;
                        builder.StoreState(offset,
                            builder.Choose(accept, value, builder.LoadState(offset, J.IrType.I32)));
                    }
                    if (register == baseRegister)
                        loadedBase = builder.Binary(J.IrOp.Or, loadedBase,
                            builder.Binary(J.IrOp.And, accept, sameBank, J.IrType.I32), J.IrType.I32);
                }
                else
                {
                    J.Value value = userRegisters
                        ? builder.Call(N.ReadUserRegisterHelper, J.IrType.I32,
                            [builder.Constant((uint)register)], cyclesBeforeCall: 1)
                        : Operand(builder, (uint)register, pcOffset: C.StoredPcOffset);
                    if (register == baseRegister && writeBack && sequential)
                        value = builder.Choose(sameBank, updated, value);
                    J.Value success = builder.Call(N.WriteBusHelper, J.IrType.I32,
                        [busAddress, value, builder.Constant(sequential ? 1u : 0u), user, builder.Constant(0u)],
                        cyclesBeforeCall: 1);
                    aborted = builder.Binary(J.IrOp.Or, aborted,
                        EqualZero(builder, success), J.IrType.I32);
                }
                sequential = true;
                address = builder.Binary(J.IrOp.Add, address,
                    builder.Constant((uint)C.WordBytes), J.IrType.I32);
            }
            if (baseRegister != C.ProgramCounter)
            {
                int offset = checked((int)baseRegister * C.WordBytes);
                J.Value successValue = builder.LoadState(offset, J.IrType.I32);
                if (writeBack)
                    successValue = builder.Choose(EqualZero(builder, loadedBase), updated, successValue);
                builder.StoreState(offset, builder.Choose(aborted,
                    writeBack ? updated : original, successValue));
            }
            if (load)
            {
                builder.Call(N.MergeCycleHelper, null, [], cyclesBeforeCall: 1);
                prefix = checked(prefix + 1);
            }
            GuardFault(builder, aborted, N.DataFault, prefix);
            if (load && hasPc)
                builder.Call(N.ProgramCounterHelper, null,
                    [loadedPc, builder.Constant(restoreStatus ? 1u : 0u)], cyclesBeforeCall: 2);
        }
    }
}
