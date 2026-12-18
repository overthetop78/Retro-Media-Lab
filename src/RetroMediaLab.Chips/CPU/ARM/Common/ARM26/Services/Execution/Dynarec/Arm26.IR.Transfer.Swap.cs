using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static void EmitSwap(J.Builder builder,
            uint instruction, Arm26Model model, uint prefix)
        {
            if (model == Arm26Model.Arm2)
            {
                GuardFault(builder, builder.Constant(1u), N.UndefinedFault, prefix);
                return;
            }
            uint baseRegister = (instruction >> C.BaseRegisterShift) & C.RegisterMask;
            uint destination = (instruction >> C.DestinationRegisterShift) & C.RegisterMask;
            bool octet = (instruction & C.ByteTransfer) != 0;
            J.Value address = Operand(builder, baseRegister, includeStatus: false);
            GuardAddress(builder, address, prefix);
            J.Value source = Operand(builder, instruction & C.RegisterMask,
                pcOffset: C.StoredPcOffset);
            J.Value encoded = builder.Call(N.SwapBusHelper, J.IrType.I64,
                [address, source, BusUser(builder), builder.Constant(octet ? 1u : 0u)],
                cyclesBeforeCall: 1);
            GuardFault(builder, EqualZero(builder, ReadSuccess(builder, encoded)),
                N.DataFault, prefix);
            J.Value value = builder.Unary(J.IrOp.Truncate, encoded, J.IrType.I32);
            if (!octet)
                value = RotateLoadedWord(builder, value, address);
            builder.Call(N.InternalCycleHelper, null, [], cyclesBeforeCall: 1);
            if (destination == C.ProgramCounter)
                builder.Call(N.ProgramCounterHelper, null,
                    [value, builder.Constant(0u)], cyclesBeforeCall: 1);
            else
                builder.StoreState(checked((int)destination * C.WordBytes), value);
        }
    }
}
