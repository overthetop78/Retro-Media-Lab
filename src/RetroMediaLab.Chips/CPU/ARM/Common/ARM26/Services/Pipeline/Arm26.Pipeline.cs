using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void RefillPipeline()
    {
        _address &= C.AddressMask;
        _prefetchAborts[0] = !ReadWord(_address, false, Mode == Arm26Mode.User, true, out _pipeline[0]);
        _prefetchAborts[1] = !ReadWord((_address + C.WordBytes) & C.AddressMask,
            true, Mode == Arm26Mode.User, true, out _pipeline[1]);
        _pipelineReady = true;
        _nextFetchSequential = true;
    }

    private void SetProgramCounter(uint value, bool restoreStatus = false)
    {
        if (restoreStatus) SetStatus(value);
        _address = value & C.AddressMask;
        _deferredOperandMode = null;
        RefillPipeline();
    }
}
