namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemClock.Interfaces;

/// <summary>A clock input accepting exact, output-stable complete periods.</summary>
public interface IStableClockPeriodReceiver
{
    void SetClock(bool high);
    /// <summary>Accept up to the offered low-to-low periods, without any observable
    /// output notification. Retain all internal phases, counters and elapsed time.
    /// Return zero at an input/event boundary; the source then delivers real edges.</summary>
    int AdvanceStablePeriods(int maximumPeriods);

    /// <summary>Complete periods preserving the input phase. Historical receivers
    /// can refuse high-to-high periods and receive their ordinary edges instead.</summary>
    int AdvanceStablePeriods(int maximumPeriods, bool startHigh)
        => startHigh ? 0 : AdvanceStablePeriods(maximumPeriods);
}
