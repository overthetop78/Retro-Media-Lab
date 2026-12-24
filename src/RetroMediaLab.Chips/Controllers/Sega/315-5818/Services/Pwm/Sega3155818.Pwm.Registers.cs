namespace RetroMediaLab.Chips.Controllers.Sega.Chip3155818;

public sealed partial class Sega3155818
{
    public ushort Read(int offset, uint tick) => ReadAtMasterClockThirds(offset, (long)tick * PwmTimeUnitsPerMasterClock);

    public ushort ReadAtMasterClockThirds(int offset, long time)
    {
        UpdateAtMasterClockThirds(time);
        int Status(int channel) => (_count[channel] == 0 ? PwmFifoEmptyStatus : 0) | (_count[channel] == PwmFifoDepth ? PwmFifoFullStatus : 0);
        return (offset & PwmRegisterOffsetMask) switch
        {
            PwmControlOffset => _control, PwmCycleOffset => _cycle, PwmLeftPulseOffset => (ushort)Status(0), PwmRightPulseOffset => (ushort)Status(1),
            PwmMonoPulseOffset => (ushort)((_count[0] == 0 && _count[1] == 0 ? PwmFifoEmptyStatus : 0) | (_count[0] == PwmFifoDepth || _count[1] == PwmFifoDepth ? PwmFifoFullStatus : 0)), _ => 0
        };
    }

    public void Write(int offset, ushort value, uint tick) =>
        WriteAtMasterClockThirds(offset, value, (long)tick * PwmTimeUnitsPerMasterClock, ushort.MaxValue);

    public void WriteAtMasterClockThirds(int offset, ushort value, long time, ushort mask)
    {
        UpdateAtMasterClockThirds(time);
        ushort Merge(ushort previous) => (ushort)((previous & ~mask) | (value & mask));
        switch (offset & PwmRegisterOffsetMask)
        {
            case PwmControlOffset:
                _control = (ushort)(Merge(_control) & PwmControlMask);
                if ((mask & PwmTimerMask) != 0) _periods = 0;
                if ((_control & PwmOutputModeMask) == 0) PublishOutput((uint)(time / PwmTimeUnitsPerMasterClock), 0, 0);
                if ((_control & PwmDmaEnableMask) == 0)
                {
                    _dmaRequest = false;
                    InterruptChanged?.Invoke();
                }
                break;
            case PwmCycleOffset:
                _cycle = (ushort)(Merge(_cycle) & PwmSampleMask);
                _nextTick = time + Period * PwmPeriodTimeUnits;
                break;
            case PwmLeftPulseOffset:
            case PwmRightPulseOffset:
            case PwmMonoPulseOffset:
                int latch = ((offset & PwmRegisterOffsetMask) - PwmLeftPulseOffset) / sizeof(ushort);
                _writeLatch[latch] = (ushort)(Merge(_writeLatch[latch]) & PwmSampleMask);
                if ((mask & byte.MaxValue) == 0) break;
                if (latch != 1) Push(0, _writeLatch[latch]);
                if (latch != 0) Push(1, _writeLatch[latch]);
                break;
        }
    }
}
