using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    public void Step()
    {
#if DEBUG && !DEBUG_OPTIMIZED
        if (!_pipelineReady)
            RefillPipeline();

        if (bus.Fiq && (_status & Arm26Constants.FiqDisable) == 0)
        {
            EnterException(
                Arm26Constants.FiqVector,
                Arm26Mode.Fiq,
                _address + Arm26Constants.ExceptionReturnOffset,
                maskFiq: true);

            return;
        }

        if (bus.Irq && (_status & Arm26Constants.IrqDisable) == 0)
        {
            EnterException(
                Arm26Constants.IrqVector,
                Arm26Mode.Irq,
                _address + Arm26Constants.ExceptionReturnOffset);

            return;
        }

        InstructionAddress = _address;

        if (_prefetchAborts[0])
        {
            EnterException(
                Arm26Constants.PrefetchAbortVector,
                Arm26Mode.Supervisor,
                InstructionAddress +
                Arm26Constants.ExceptionReturnOffset);

            return;
        }

        var instruction = _pipeline[0];

        _operandMode = _deferredOperandMode ?? Mode;
        _deferredOperandMode = null;

        _pipeline[0] = _pipeline[1];
        _prefetchAborts[0] = _prefetchAborts[1];

        _prefetchAborts[1] = !ReadWord(
            (_address + Arm26Constants.OperandPcOffset) & Arm26Constants.AddressMask,
            _nextFetchSequential,
            Mode == Arm26Mode.User,
            true,
            out _pipeline[1]);

        _nextFetchSequential = true;
        _address = (_address + Arm26Constants.WordBytes) & Arm26Constants.AddressMask;

        Instructions++;

        var condition =
            (ArmCondition)(instruction >> Arm26Constants.ConditionShift);

        if (condition != ArmCondition.Always &&
            !ConditionPassed(condition))
            return;
#else
        if (!TryBeginInstruction(out var instruction) ||
            !InstructionConditionPassed(instruction))
            return;
#endif


        Execute(instruction);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool TryBeginInstruction(out uint instruction)
    {
        instruction = 0;
        if (!_pipelineReady) RefillPipeline();
        if (bus.Fiq && (_status & Arm26Constants.FiqDisable) == 0)
        {
            EnterException(Arm26Constants.FiqVector, Arm26Mode.Fiq, _address + Arm26Constants.ExceptionReturnOffset, maskFiq: true);
            return false;
        }
        if (bus.Irq && (_status & Arm26Constants.IrqDisable) == 0)
        {
            EnterException(Arm26Constants.IrqVector, Arm26Mode.Irq, _address + Arm26Constants.ExceptionReturnOffset);
            return false;
        }
        InstructionAddress = _address;
        if (_prefetchAborts[0])
        {
            EnterException(Arm26Constants.PrefetchAbortVector, Arm26Mode.Supervisor, InstructionAddress + Arm26Constants.ExceptionReturnOffset);
            return false;
        }
        instruction = _pipeline[0];
        _operandMode = _deferredOperandMode ?? Mode;
        _deferredOperandMode = null;
        _pipeline[0] = _pipeline[1];
        _prefetchAborts[0] = _prefetchAborts[1];
        _prefetchAborts[1] = !ReadWord((_address + Arm26Constants.OperandPcOffset) & Arm26Constants.AddressMask,
            _nextFetchSequential, Mode == Arm26Mode.User, true, out _pipeline[1]);
        _nextFetchSequential = true;
        _address = (_address + Arm26Constants.WordBytes) & Arm26Constants.AddressMask;
        Instructions++;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool InstructionConditionPassed(uint instruction)
    {
        var condition = (ArmCondition)(instruction >> Arm26Constants.ConditionShift);
        return condition == ArmCondition.Always || ConditionPassed(condition);
    }

    private bool ConditionPassed(ArmCondition condition) =>
        (Arm26Constants.GetConditionMask((int)condition) & (1u << (int)(_status >> Arm26Constants.ConditionShift))) != 0;
}
