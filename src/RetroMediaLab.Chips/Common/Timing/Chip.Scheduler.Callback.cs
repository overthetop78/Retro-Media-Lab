namespace RetroMediaLab.Chips.Common.Timing;

public delegate int ChipSchedulerCallback(int tag, int scheduledCycles, int jitter, nint argument);
