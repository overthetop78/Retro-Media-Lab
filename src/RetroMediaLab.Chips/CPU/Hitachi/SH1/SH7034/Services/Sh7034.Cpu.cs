using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Constants;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Services;

public sealed partial class Sh7034<TBus>
{
    private readonly Sh1Core _cpu = new(cacheEmulationEnabled: true, dmaTimingEnabled: false);
    private Sh1Bus? _cpuMemory;

    public bool UseDynarec { get => _cpu.UseDynarec; set => _cpu.UseDynarec = value; }

    public void ConfigureCpu(Sh7034CpuConnections connections)
    {
        ArgumentNullException.ThrowIfNull(connections);
        ArgumentNullException.ThrowIfNull(connections.FetchInstructions);
        if (connections.FetchInstructions.Count != Sh7034CpuConstants.FetchSlots)
            throw new ArgumentException(nameof(connections));
        foreach (var fetchInstruction in connections.FetchInstructions)
            ArgumentNullException.ThrowIfNull(fetchInstruction);
        ArgumentNullException.ThrowIfNull(connections.NotifyWrite);
        ArgumentNullException.ThrowIfNull(connections.ReadCacheRefill);
        ArgumentNullException.ThrowIfNull(connections.DmaAccess);
        ArgumentNullException.ThrowIfNull(connections.CheckWait);
        ArgumentNullException.ThrowIfNull(connections.ReadDivisionInterruptPriority);
        if (_cpuMemory is not null)
            throw new InvalidOperationException(Sh7034CpuConstants.MemoryAlreadyConfigured);

        var memory = new Sh1Bus(_cpu, connections.NotifyWrite,
            new Sh1BusConnections(Read8, Read16, Read32, Write8, Write16, Write32,
                ExecuteDma, RunOnchipCycles));
        memory.InstructionFetchList = connections.FetchInstructions.ToArray();
        memory.ReadDivisionInterruptPriority = connections.ReadDivisionInterruptPriority;
        memory.FillMemoryArea(0, 0xFFF, new Sh1Bus.MemoryHandlers(
            static _ => 0, static (_, _) => { }, static _ => 0,
            static (_, _) => { }, static _ => 0, static (_, _) => { }));
        memory.Initialize(new Sh2ExternalBusConnections(
            connections.ReadCacheRefill, connections.DmaAccess,
            connections.WaitAddressMask, connections.WaitAddressValue),
            connections.CheckWait, connections.WaitAddressMask, connections.WaitAddressValue);
        _cpuMemory = memory;
    }

    public void ResetCpu() => _cpu.Reset();
    public void PowerOnCpu() => _cpu.PowerOn(CpuMemory);
    public void ExecuteCpu(uint cycles, ISerialDevice serialDevice)
        => _cpu.ExecuteSh1(CpuMemory, cycles, serialDevice);
    public void SendInterrupt(int vector, int level) => _cpu.SendInterrupt(vector, level);
    public void ReleaseExecutionResources() => _cpu.ReleaseExecutionResources();
    public void Dispose() => _cpu.Dispose();

    private Sh1Bus CpuMemory => _cpuMemory
        ?? throw new InvalidOperationException(Sh7034CpuConstants.MemoryNotConfigured);
}
