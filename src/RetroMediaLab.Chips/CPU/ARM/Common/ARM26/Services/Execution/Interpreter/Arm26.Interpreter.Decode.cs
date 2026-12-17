using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void Execute(uint instruction)
    {
        switch ((instruction >> C.InstructionClassShift) & C.InstructionClassMask)
        {
            case C.InstructionClassData:
                if ((instruction & C.SwapMask) == C.SwapPattern) Swap(instruction);
                else if ((instruction & C.MultiplyMask) == C.MultiplyPattern) Multiply(instruction);
                else if ((instruction & C.InvalidRegisterShiftMask) == C.InvalidRegisterShiftMask) UndefinedInstruction();
                else DataProcessing(instruction);
                break;
            case C.InstructionClassImmediateData:
                DataProcessing(instruction);
                break;
            case C.InstructionClassImmediateTransfer:
            case C.InstructionClassRegisterTransfer:
                if ((instruction & C.UndefinedTransferMask) == C.UndefinedTransferMask) UndefinedInstruction();
                else SingleTransfer(instruction);
                break;
            case C.InstructionClassBlockTransfer:
                BlockTransfer(instruction);
                break;
            case C.InstructionClassBranch:
                if ((instruction & C.BranchLink) != 0)
                    _registers[C.LinkRegister] = ((InstructionAddress + C.BranchReturnOffset) & C.AddressMask) | _status;
                var displacement = (int)(instruction << C.BranchSignShift) >> C.BranchScaleShift;
                SetProgramCounter(unchecked(InstructionAddress + C.OperandPcOffset + (uint)displacement));
                break;
            default:
                if ((instruction & C.SoftwareInterruptMask) == C.SoftwareInterruptPattern)
                    EnterException(C.SoftwareInterruptVector, Arm26Mode.Supervisor, InstructionAddress + C.ExceptionReturnOffset);
                else CoprocessorInstruction(instruction);
                break;
        }
    }
}
