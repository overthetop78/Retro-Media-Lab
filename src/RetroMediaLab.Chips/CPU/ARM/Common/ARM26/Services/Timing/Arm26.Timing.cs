using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using A3 = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void InternalCycle()
    {
        if (_cacheFillLine != A3.NoPendingCacheLine) { ReadPendingCacheWord(); return; }
        Cycles++;
        bus.InternalCycle();
    }

    private void MergeInternalCycle()
    {
        if (model == Arm26Model.Arm3) { InternalCycle(); return; }
        Cycles++;
        bus.MergeInternalCycle();
        _nextFetchSequential = false;
    }
}
