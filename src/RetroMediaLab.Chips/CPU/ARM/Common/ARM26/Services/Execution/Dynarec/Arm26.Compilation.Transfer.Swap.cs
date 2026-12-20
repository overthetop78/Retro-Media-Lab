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
        private void EmitSwap(Dynarec.RegionBuilder builder,
            uint instruction, Arm26Model model, uint prefix)
        {
            if (model == Arm26Model.Arm2)
            {
                GuardFault(builder, Arm26Compilation.Constant(builder, 1u), Arm26CompilationConstants.UndefinedFault, prefix);
                return;
            }
            uint baseRegister = (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask;
            uint destination = (instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask;
            bool octet = (instruction & Arm26Constants.ByteTransfer) != 0;
            Dynarec.Value address = Operand(builder, baseRegister, includeStatus: false);
            GuardAddress(builder, address, prefix);
            Dynarec.Value source = Operand(builder, instruction & Arm26Constants.RegisterMask,
                pcOffset: Arm26Constants.StoredPcOffset);
            Dynarec.Value encoded = CallService(builder, Arm26CompilationConstants.SwapBusHelper, Dynarec.DataType.I64,
                [address, source, BusUser(builder), Arm26Compilation.Constant(builder, octet ? 1u : 0u)]);
            GuardFault(builder, EqualZero(builder, ReadSuccess(builder, encoded)),
                Arm26CompilationConstants.DataFault, prefix);
            Dynarec.Value value = Arm26Compilation.EmitUnary(builder, Dynarec.IrOp.Truncate, encoded, Dynarec.DataType.I32);
            if (!octet)
                value = RotateLoadedWord(builder, value, address);
            CallService(builder, Arm26CompilationConstants.InternalCycleHelper, null, []);
            if (destination == Arm26Constants.ProgramCounter)
                CallService(builder, Arm26CompilationConstants.ProgramCounterHelper, null,
                    [value, Arm26Compilation.Constant(builder, 0u)]);
            else
                StoreState(builder, checked((int)destination * Arm26Constants.WordBytes), value);
        }
    }
}
