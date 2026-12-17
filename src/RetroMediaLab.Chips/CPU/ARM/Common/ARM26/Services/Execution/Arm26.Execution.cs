using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using D = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26DynarecConstants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    public void Step()
    {
#if DEBUG && !DEBUG_OPTIMIZED
        if (!_pipelineReady)
            RefillPipeline();

        if (bus.Fiq && (_status & C.FiqDisable) == 0)
        {
            EnterException(
                C.FiqVector,
                Arm26Mode.Fiq,
                _address + C.ExceptionReturnOffset,
                maskFiq: true);

            return;
        }

        if (bus.Irq && (_status & C.IrqDisable) == 0)
        {
            EnterException(
                C.IrqVector,
                Arm26Mode.Irq,
                _address + C.ExceptionReturnOffset);

            return;
        }

        InstructionAddress = _address;

        if (_prefetchAborts[0])
        {
            EnterException(
                C.PrefetchAbortVector,
                Arm26Mode.Supervisor,
                InstructionAddress +
                C.ExceptionReturnOffset);

            return;
        }

        var instruction = _pipeline[0];

        _operandMode = _deferredOperandMode ?? Mode;
        _deferredOperandMode = null;

        _pipeline[0] = _pipeline[1];
        _prefetchAborts[0] = _prefetchAborts[1];

        _prefetchAborts[1] = !ReadWord(
            (_address + C.OperandPcOffset) & C.AddressMask,
            _nextFetchSequential,
            Mode == Arm26Mode.User,
            true,
            out _pipeline[1]);

        _nextFetchSequential = true;
        _address = (_address + C.WordBytes) & C.AddressMask;

        Instructions++;

        var condition =
            (ArmCondition)(instruction >> C.ConditionShift);

        if (condition != ArmCondition.Always &&
            !ConditionPassed(condition))
            return;
#else
        if (!TryBeginInstruction(out var instruction) ||
            !InstructionConditionPassed(instruction))
            return;
#endif

        if (_nativeEntries is not null &&
            (instruction & D.CandidateRejectMask) == 0 &&
            _operandMode == Mode &&
            TryExecuteNative(instruction))
            return;

        Execute(instruction);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool TryBeginInstruction(out uint instruction)
    {
        instruction = 0;
        if (!_pipelineReady) RefillPipeline();
        if (bus.Fiq && (_status & C.FiqDisable) == 0)
        {
            EnterException(C.FiqVector, Arm26Mode.Fiq, _address + C.ExceptionReturnOffset, maskFiq: true);
            return false;
        }
        if (bus.Irq && (_status & C.IrqDisable) == 0)
        {
            EnterException(C.IrqVector, Arm26Mode.Irq, _address + C.ExceptionReturnOffset);
            return false;
        }
        InstructionAddress = _address;
        if (_prefetchAborts[0])
        {
            EnterException(C.PrefetchAbortVector, Arm26Mode.Supervisor, InstructionAddress + C.ExceptionReturnOffset);
            return false;
        }
        instruction = _pipeline[0];
        _operandMode = _deferredOperandMode ?? Mode;
        _deferredOperandMode = null;
        _pipeline[0] = _pipeline[1];
        _prefetchAborts[0] = _prefetchAborts[1];
        _prefetchAborts[1] = !ReadWord((_address + C.OperandPcOffset) & C.AddressMask,
            _nextFetchSequential, Mode == Arm26Mode.User, true, out _pipeline[1]);
        _nextFetchSequential = true;
        _address = (_address + C.WordBytes) & C.AddressMask;
        Instructions++;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool InstructionConditionPassed(uint instruction)
    {
        var condition = (ArmCondition)(instruction >> C.ConditionShift);
        return condition == ArmCondition.Always || ConditionPassed(condition);
    }

    private bool ConditionPassed(ArmCondition condition) =>
        (C.GetConditionMask((int)condition) & (1u << (int)(_status >> C.ConditionShift))) != 0;
}
