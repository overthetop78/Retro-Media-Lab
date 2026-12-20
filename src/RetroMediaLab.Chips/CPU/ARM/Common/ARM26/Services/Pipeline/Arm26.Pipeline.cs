using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void RefillPipeline()
    {
        _address &= Arm26Constants.AddressMask;
        _prefetchAborts[0] = !ReadWord(_address, false, Mode == Arm26Mode.User, true, out _pipeline[0]);
        _prefetchAborts[1] = !ReadWord((_address + Arm26Constants.WordBytes) & Arm26Constants.AddressMask,
            true, Mode == Arm26Mode.User, true, out _pipeline[1]);
        _pipelineReady = true;
        _nextFetchSequential = true;
    }

    private void SetProgramCounter(uint value, bool restoreStatus = false)
    {
        if (restoreStatus) SetStatus(value);
        _address = value & Arm26Constants.AddressMask;
        _deferredOperandMode = null;
        RefillPipeline();
    }
}
