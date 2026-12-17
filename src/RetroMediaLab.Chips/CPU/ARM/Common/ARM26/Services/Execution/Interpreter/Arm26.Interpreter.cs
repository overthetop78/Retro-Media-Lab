using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    public void Step()
    {
        if (!_pipelineReady) RefillPipeline();
        if (bus.Fiq && (_status & C.FiqDisable) == 0)
        {
            EnterException(C.FiqVector, Arm26Mode.Fiq, _address + C.ExceptionReturnOffset, maskFiq: true);
            return;
        }
        if (bus.Irq && (_status & C.IrqDisable) == 0)
        {
            EnterException(C.IrqVector, Arm26Mode.Irq, _address + C.ExceptionReturnOffset);
            return;
        }
        InstructionAddress = _address;
        if (_prefetchAborts[0])
        {
            EnterException(C.PrefetchAbortVector, Arm26Mode.Supervisor, InstructionAddress + C.ExceptionReturnOffset);
            return;
        }
        var instruction = _pipeline[0];
        _operandMode = _deferredOperandMode ?? Mode;
        _deferredOperandMode = null;
        _pipeline[0] = _pipeline[1];
        _prefetchAborts[0] = _prefetchAborts[1];
        _prefetchAborts[1] = !ReadWord((_address + C.OperandPcOffset) & C.AddressMask,
            _nextFetchSequential, Mode == Arm26Mode.User, true, out _pipeline[1]);
        _nextFetchSequential = true;
        _address = (_address + C.WordBytes) & C.AddressMask;
        Instructions++;
        if (!ConditionPassed((ArmCondition)(instruction >> C.ConditionShift))) return;
        Execute(instruction);
    }

    private bool ConditionPassed(ArmCondition condition)
    {
        var zero = (_status & C.Zero) != 0;
        var carry = (_status & C.Carry) != 0;
        var negative = (_status & C.Negative) != 0;
        var overflow = (_status & C.Overflow) != 0;
        return condition switch
        {
            ArmCondition.Equal => zero,
            ArmCondition.NotEqual => !zero,
            ArmCondition.CarrySet => carry,
            ArmCondition.CarryClear => !carry,
            ArmCondition.Negative => negative,
            ArmCondition.Positive => !negative,
            ArmCondition.Overflow => overflow,
            ArmCondition.NoOverflow => !overflow,
            ArmCondition.Higher => carry && !zero,
            ArmCondition.LowerOrSame => !carry || zero,
            ArmCondition.GreaterOrEqual => negative == overflow,
            ArmCondition.LessThan => negative != overflow,
            ArmCondition.GreaterThan => !zero && negative == overflow,
            ArmCondition.LessOrEqual => zero || negative != overflow,
            ArmCondition.Always => true,
            _ => false
        };
    }
}
