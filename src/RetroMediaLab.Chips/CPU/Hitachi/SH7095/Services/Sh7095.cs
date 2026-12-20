using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095 : ISh2Bus, IDisposable
{
    internal Sh2<CpuBus> Cpu { get; }

    public Sh7095(ISh2Bus external) : this(external, null) { }

    public Sh7095(ISh2Bus external, bool? busSlave) : this(external, busSlave, Enums.Sh7095ClockMode.ExternalDirect) { }

    public Sh7095(ISh2Bus external, bool? busSlave, Enums.Sh7095ClockMode clockMode)
    {
        _clockMode = ValidateClockMode(clockMode);
        _external = external; _busSlave = busSlave;
        _physicalBus = external as Interfaces.ISh7095ExternalBus;
        if (_physicalBus is not null && (_physicalBus.Area0Width is not (1 or 2 or 4) || busSlave is null))
            throw new ArgumentException("A physical bus requires valid CS0 mode pins and an explicit master/slave mode.", nameof(external));
        Cpu = new Sh2<CpuBus>(new CpuBus(this)); Reset(); }

    public int Execute(int clocks)
    {
        if (clocks <= 0) return 0;
        int executedTotal = 0;
        uint generation = _signalGeneration;
        while (executedTotal < clocks)
        {
            if (Cpu.StopBeforeExecution()) break;
            ulong before = _elapsedClocks;
            _executingCpu = true;
            try
            {
                int remaining = clocks - executedTotal;
                if (WatchdogInternalResetActive || InStandby)
                {
                    int idle = _nextPeripheralEvent <= Ticks ? 0 : (int)Math.Min((ulong)remaining, _nextPeripheralEvent - Ticks);
                    if (idle == 0) AdvanceCycles(0);
                    else Cpu.Idle(idle);
                }
                else Cpu.Execute(remaining);
            }
            catch (CpuTransitionException) { } // The old frame is discarded; no hardware exception is synthesized.
            finally
            {
                _executingCpu = false;
                CompleteCpuTransition();
                CompleteWatchdogCpuReset();
            }
            int consumed = checked((int)(_elapsedClocks - before));
            executedTotal = checked(executedTotal + consumed);
            if (Cpu.ExecutionStopped) break;
            if (generation != _signalGeneration)
            {
                if (_watchdogResetGeneration != _signalGeneration) return executedTotal;
                generation = _signalGeneration;
            }
            if (consumed == 0) break;
        }
        return executedTotal;
    }
}
