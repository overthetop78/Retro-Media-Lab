using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095 : ISh2Bus, ISh2NativeMappedBus
{
    public Sh2<CpuBus> Cpu { get; }

    public Sh7095(ISh2Bus external) : this(external, null) { }

    public Sh7095(ISh2Bus external, bool? busSlave) { _external = external; _busSlave = busSlave; Cpu = Sh2<CpuBus>.CreateNative(new CpuBus(this), external.GetType()); Reset(); }

    public int Execute(int clocks) => Cpu.Execute(clocks);
}
