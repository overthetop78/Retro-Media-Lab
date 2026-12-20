using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{
    private static Sh2MemoryHandlers CoordinateCpuBus(Sh2MemoryHandlers handlers, object? gate)
    {
        if (gate is null) return handlers;
        return new(
            address => { lock (gate) return handlers.ReadByte(address); },
            (address, value) => { lock (gate) handlers.WriteByte(address, value); },
            address => { lock (gate) return handlers.ReadWord(address); },
            (address, value) => { lock (gate) handlers.WriteWord(address, value); },
            address => { lock (gate) return handlers.ReadLong(address); },
            (address, value) => { lock (gate) handlers.WriteLong(address, value); });
    }

    private static void CoordinateCpuFetch(Sh2Bus bus, object? gate)
    {
        if (gate is null) return;
        var wrappers = new Dictionary<Func<Sh2Bus, uint, ushort>, Func<Sh2Bus, uint, ushort>>();
        for (int index = 0; index < bus.InstructionFetchList.Length; index++)
        {
            var read = bus.InstructionFetchList[index];
            if (!wrappers.TryGetValue(read, out var wrapper))
            {
                wrapper = (owner, address) => { lock (gate) return read(owner, address); };
                wrappers.Add(read, wrapper);
            }
            bus.InstructionFetchList[index] = wrapper;
        }
        var refill = bus.ReadCacheRefill;
        var dma = bus.DmaAccess;
        bus.ReadCacheRefill = address => { lock (gate) return refill(address); };
        bus.DmaAccess = (address, data, read, size) =>
        {
            lock (gate) return dma(address, data, read, size);
        };
    }
}
