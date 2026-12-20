using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void EnterException(uint vector, Arm26Mode mode, uint returnAddress, bool maskFiq = false)
    {
        var saved = (returnAddress & Arm26Constants.AddressMask) | _status;
        SetMode(mode);
        _registers[Arm26Constants.LinkRegister] = saved;
        _status |= Arm26Constants.IrqDisable;
        if (maskFiq) _status |= Arm26Constants.FiqDisable;
        _address = vector;
        _deferredOperandMode = null;
        RefillPipeline();
    }

    private void UndefinedInstruction()
    {
        // Priorité matérielle des premiers ARM : un abandon déjà présent dans le pipeline
        // peut masquer le piège d’une instruction indéfinie en fin de page.
        var vector = _prefetchAborts[0] || _prefetchAborts[1] ? Arm26Constants.PrefetchAbortVector : Arm26Constants.UndefinedVector;
        EnterException(vector, Arm26Mode.Supervisor, InstructionAddress + Arm26Constants.ExceptionReturnOffset);
    }

    private void DataAbort() => EnterException(Arm26Constants.DataAbortVector, Arm26Mode.Supervisor, InstructionAddress + Arm26Constants.AbortReturnOffset);
    private void AddressException() => EnterException(Arm26Constants.AddressExceptionVector, Arm26Mode.Supervisor, InstructionAddress + Arm26Constants.AbortReturnOffset);
    private static bool ValidDataAddress(uint address) => (address & ~Arm26Constants.AddressByteMask) == 0;
}
