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
        ulong start = Ticks;
        while (Ticks - start < (uint)clocks)
        {
            CompleteWatchdogCpuReset();
            int remaining = clocks - checked((int)(Ticks - start));
            if (WatchdogInternalResetActive)
            {
                Cpu.Idle((int)Math.Min((ulong)remaining, _watchdogInternalResetUntil - Ticks));
                continue;
            }
            int executed;
            _executingCpu = true;
            try { executed = Cpu.Execute(remaining); }
            finally { _executingCpu = false; CompleteWatchdogCpuReset(); }
            if (executed == 0) break;
        }
        return checked((int)(Ticks - start));
    }
}
