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
                ExecuteBranch(instruction);
                break;
            default:
                if ((instruction & C.SoftwareInterruptMask) == C.SoftwareInterruptPattern)
                    ExecuteSoftwareInterrupt();
                else CoprocessorInstruction(instruction);
                break;
        }
    }

    private void ExecuteBranch(uint instruction) =>
        ExecuteDecodedBranch((instruction & C.BranchLink) != 0,
            (int)(instruction << C.BranchSignShift) >> C.BranchScaleShift);

    private void ExecuteDecodedBranch(bool link, int displacement)
    {
        if (link)
            _registers[C.LinkRegister] = ((InstructionAddress + C.BranchReturnOffset) & C.AddressMask) | _status;
        SetProgramCounter(unchecked(InstructionAddress + C.OperandPcOffset + (uint)displacement));
    }

    private void ExecuteSoftwareInterrupt() =>
        EnterException(C.SoftwareInterruptVector, Arm26Mode.Supervisor, InstructionAddress + C.ExceptionReturnOffset);
}
