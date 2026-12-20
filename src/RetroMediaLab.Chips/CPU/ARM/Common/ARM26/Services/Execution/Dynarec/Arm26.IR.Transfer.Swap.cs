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
        private static void EmitSwap(JitApi.Builder builder,
            uint instruction, Arm26Model model, uint prefix)
        {
            if (model == Arm26Model.Arm2)
            {
                GuardFault(builder, builder.Constant(1u), Arm26JitConstants.UndefinedFault, prefix);
                return;
            }
            uint baseRegister = (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask;
            uint destination = (instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask;
            bool octet = (instruction & Arm26Constants.ByteTransfer) != 0;
            JitApi.Value address = Operand(builder, baseRegister, includeStatus: false);
            GuardAddress(builder, address, prefix);
            JitApi.Value source = Operand(builder, instruction & Arm26Constants.RegisterMask,
                pcOffset: Arm26Constants.StoredPcOffset);
            JitApi.Value encoded = builder.Call(Arm26JitConstants.SwapBusHelper, JitApi.IrType.I64,
                [address, source, BusUser(builder), builder.Constant(octet ? 1u : 0u)],
                cyclesBeforeCall: 1);
            GuardFault(builder, EqualZero(builder, ReadSuccess(builder, encoded)),
                Arm26JitConstants.DataFault, prefix);
            JitApi.Value value = builder.Unary(JitApi.IrOp.Truncate, encoded, JitApi.IrType.I32);
            if (!octet)
                value = RotateLoadedWord(builder, value, address);
            builder.Call(Arm26JitConstants.InternalCycleHelper, null, [], cyclesBeforeCall: 1);
            if (destination == Arm26Constants.ProgramCounter)
                builder.Call(Arm26JitConstants.ProgramCounterHelper, null,
                    [value, builder.Constant(0u)], cyclesBeforeCall: 1);
            else
                builder.StoreState(checked((int)destination * Arm26Constants.WordBytes), value);
        }
    }
}
