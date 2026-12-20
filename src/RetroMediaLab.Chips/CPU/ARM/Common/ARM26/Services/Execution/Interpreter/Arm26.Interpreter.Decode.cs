using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void Execute(uint instruction)
    {
        switch ((instruction >> Arm26Constants.InstructionClassShift) & Arm26Constants.InstructionClassMask)
        {
            case Arm26Constants.InstructionClassData:
                if ((instruction & Arm26Constants.SwapMask) == Arm26Constants.SwapPattern) Swap(instruction);
                else if ((instruction & Arm26Constants.MultiplyMask) == Arm26Constants.MultiplyPattern) Multiply(instruction);
                else if ((instruction & Arm26Constants.InvalidRegisterShiftMask) == Arm26Constants.InvalidRegisterShiftMask) UndefinedInstruction();
                else DataProcessing(instruction);
                break;
            case Arm26Constants.InstructionClassImmediateData:
                DataProcessing(instruction);
                break;
            case Arm26Constants.InstructionClassImmediateTransfer:
            case Arm26Constants.InstructionClassRegisterTransfer:
                if ((instruction & Arm26Constants.UndefinedTransferMask) == Arm26Constants.UndefinedTransferMask) UndefinedInstruction();
                else SingleTransfer(instruction);
                break;
            case Arm26Constants.InstructionClassBlockTransfer:
                BlockTransfer(instruction);
                break;
            case Arm26Constants.InstructionClassBranch:
                ExecuteBranch(instruction);
                break;
            default:
                if ((instruction & Arm26Constants.SoftwareInterruptMask) == Arm26Constants.SoftwareInterruptPattern)
                    ExecuteSoftwareInterrupt();
                else CoprocessorInstruction(instruction);
                break;
        }
    }

    private void ExecuteBranch(uint instruction) =>
        ExecuteDecodedBranch((instruction & Arm26Constants.BranchLink) != 0,
            (int)(instruction << Arm26Constants.BranchSignShift) >> Arm26Constants.BranchScaleShift);

    private void ExecuteDecodedBranch(bool link, int displacement)
    {
        if (link)
            _registers[Arm26Constants.LinkRegister] = ((InstructionAddress + Arm26Constants.BranchReturnOffset) & Arm26Constants.AddressMask) | _status;
        SetProgramCounter(unchecked(InstructionAddress + Arm26Constants.OperandPcOffset + (uint)displacement));
    }

    private void ExecuteSoftwareInterrupt() =>
        EnterException(Arm26Constants.SoftwareInterruptVector, Arm26Mode.Supervisor, InstructionAddress + Arm26Constants.ExceptionReturnOffset);
}
