using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095 : ISh2Bus, ISh2NativeMappedBus
{
    public Sh2<CpuBus> Cpu { get; }

    public Sh7095(ISh2Bus external) : this(external, null) { }

    public Sh7095(ISh2Bus external, bool? busSlave) { _external = external; _busSlave = busSlave; Cpu = Sh2<CpuBus>.CreateNative(new CpuBus(this), external.GetType()); Reset(); }

    public int Execute(int clocks)
    {
        if (clocks <= 0) return 0;
        int executedTotal = 0;
        uint generation = _signalGeneration;
        while (executedTotal < clocks)
        {
            ulong before = _elapsedClocks;
            _executingCpu = true;
            try
            {
                int remaining = clocks - executedTotal;
                if (WatchdogInternalResetActive)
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
