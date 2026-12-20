using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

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

}
