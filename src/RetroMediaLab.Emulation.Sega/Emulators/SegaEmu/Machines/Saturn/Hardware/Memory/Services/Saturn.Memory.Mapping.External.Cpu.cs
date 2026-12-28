using RetroMediaLab.Chips.Video.Sega.VDP1;
using RetroMediaLab.Chips.Video.Sega.VDP2;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;
using MemoryHandlers = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts.Sh2MemoryHandlers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{
    internal SaturnCpuExternalBus CreateExternalCpuBus(
        (Sh2MemoryHandlers Cs0, Sh2MemoryHandlers Cs1, Sh2MemoryHandlers Cs2) cartridge,
        Peripherals peripherals, Action<uint, ushort> captureMaster, Action<uint, ushort> captureSlave,
        Func<uint, bool, int>? waitStates, Action<int> advance,
        Func<ulong> nextEvent, Func<int> cyclesUntilEvent,
        Func<uint, long> codeVersion, Action<uint, int> markCode,
        Func<uint, bool> unhandledInstruction, Action<int, int> acknowledgeInterrupt,
        object? cpuBusGate)
    {
        Func<uint, ushort> fetch = address => ReadExternalInstruction(address, cartridge, peripherals);
        Func<uint, uint> refill = address => ReadCacheRefill(peripherals, cartridge, address);
        Func<uint, uint, bool, int, uint> dma = (address, data, read, size) =>
            AccessDma(captureMaster, captureSlave, peripherals, cartridge, address, data, read, size);

        Func<uint, int, bool>? readWait = peripherals.Ygr is SaturnYgrBus ygr
            ? ygr.CheckABusWait : null;

        if (cpuBusGate is not null)
        {
            var readFetch = fetch;
            var readRefill = refill;
            var transfer = dma;
            var queryVersion = codeVersion;
            var observeCode = markCode;
            if (readWait is { } queryReadWait)
                readWait = (address, size) => { lock (cpuBusGate) return queryReadWait(address, size); };
            fetch = address => { lock (cpuBusGate) return readFetch(address); };
            refill = address => { lock (cpuBusGate) return readRefill(address); };
            dma = (address, data, read, size) =>
            {
                lock (cpuBusGate) return transfer(address, data, read, size);
            };
            if (waitStates is { } queryWait)
                waitStates = (address, write) => { lock (cpuBusGate) return queryWait(address, write); };
            codeVersion = address => { lock (cpuBusGate) return queryVersion(address); };
            markCode = (address, length) => { lock (cpuBusGate) observeCode(address, length); };
        }

        var bus = new SaturnCpuExternalBus(fetch, refill, dma, waitStates ?? (static (_, _) => 0), advance,
            nextEvent, cyclesUntilEvent, codeVersion, markCode, unhandledInstruction, acknowledgeInterrupt, readWait,
            cpuBusGate is null && waitStates is null ? this : null);
        MapExternalCpuMemory(bus, cartridge, peripherals, captureMaster, captureSlave, cpuBusGate);
        return bus;
    }

    internal void InitializeExternalCpuPeripherals(SaturnCpuExternalBus master, Peripherals peripherals,
        ISh7034? sh1, Action<uint, uint> notifySh1Write, Func<int> readDivisionInterruptPriority)
    {
        peripherals.Scu.DmaMemory = CreateScuDmaMemory(peripherals);
        if (peripherals.Ygr is null) return;
        ArgumentNullException.ThrowIfNull(sh1);
        Func<uint, int, bool> checkWait = (address, size) => master.ShouldWaitForRead(address, 1 << size);
        sh1.ConfigureCpu(new Sh7034CpuConnections(CreateSh1FetchList(), notifySh1Write,
            master.Fetch32, master.AccessDma, checkWait, readDivisionInterruptPriority,
            0x0ff00000, 0x05800000));
    }

    internal Sh2NativeReadMap WordDataMap()
    {
        var regions = new List<Sh2WordReadRegion>
        {
            new(0, _biosRom),
            new((uint)_biosRom.Length, _biosRom),
            Sh2WordReadRegion.Ram(0x00200000, _lowWram)
        };
        for (uint start = 0x06000000; start < 0x08000000; start += (uint)_highWram.Length)
            regions.Add(Sh2WordReadRegion.Ram(start, _highWram));
        return new(default) { WordRegions = regions.ToArray(), StableInstructionWindows = true };
    }

    // Fetch16 sees native 16-bit words. Its high RAM aliases end before the data aliases do.
    internal ReadOnlyMemory<byte> InstructionWords(uint address)
        => ((address >> 20) & 0xff) switch
        {
            0x00 => _biosRom,
            0x02 => _lowWram,
            >= 0x60 and <= 0x6f => _highWram,
            _ => default
        };

    private ushort ReadExternalInstruction(uint address,
        (Sh2MemoryHandlers Cs0, Sh2MemoryHandlers Cs1, Sh2MemoryHandlers Cs2) cartridge,
        Peripherals peripherals)
        => ((address >> 20) & 0xFF) switch
        {
            0x00 => BiosRomMemoryReadWord(address),
            0x02 => LowWramMemoryReadWord(address),
            0x20 => cartridge.Cs0.ReadWord(address),
            0x5C => peripherals.Vdp1.RamReadWord(address),
            >= 0x60 and <= 0x6F => HighWramMemoryReadWord(address),
            _ => 0xFFFF
        };

    internal void MapExternalCpuMemory(SaturnCpuExternalBus bus,
        (Sh2MemoryHandlers Cs0, Sh2MemoryHandlers Cs1, Sh2MemoryHandlers Cs2) cartridge,
        Peripherals peripherals, Action<uint, ushort> captureMaster,
        Action<uint, ushort> captureSlave, object? cpuBusGate)
    {
        void FillMemoryArea(int start, int end, Sh2MemoryHandlers handlers)
            => bus.FillMemoryArea(start, end, CoordinateCpuBus(handlers, cpuBusGate));
        MapCpuMemory(FillMemoryArea, cartridge, peripherals, captureMaster, captureSlave);
    }

    private void MapCpuMemory(Action<int, int, Sh2MemoryHandlers> fillMemoryArea,
        (Sh2MemoryHandlers Cs0, Sh2MemoryHandlers Cs1, Sh2MemoryHandlers Cs2) cartridge,
        Peripherals peripherals, Action<uint, ushort> captureMaster, Action<uint, ushort> captureSlave)
    {
        fillMemoryArea(0x000, 0xFFF, Unhandled);
        fillMemoryArea(0x000, 0x00F, new MemoryHandlers(
            BiosRomMemoryReadByte, BiosRomMemoryWriteByte, BiosRomMemoryReadWord, BiosRomMemoryWriteWord, BiosRomMemoryReadLong, BiosRomMemoryWriteLong));
        Smpc smpc = peripherals.Smpc;
        fillMemoryArea(0x010, 0x017, new MemoryHandlers(
            smpc.ReadByte, smpc.WriteByte, smpc.ReadWord, smpc.WriteWord, smpc.ReadLong, smpc.WriteLong));
        fillMemoryArea(0x018, 0x01F, new MemoryHandlers(
            BupRamMemoryReadByte, BupRamMemoryWriteByte, BupRamMemoryReadWord, BupRamMemoryWriteWord, BupRamMemoryReadLong, BupRamMemoryWriteLong));
        fillMemoryArea(0x020, 0x02F, new MemoryHandlers(
            LowWramMemoryReadByte, LowWramMemoryWriteByte, LowWramMemoryReadWord, LowWramMemoryWriteWord, LowWramMemoryReadLong, LowWramMemoryWriteLong));
        fillMemoryArea(0x100, 0x17F, Unhandled with { WriteWord = captureSlave });
        fillMemoryArea(0x180, 0x1FF, Unhandled with { WriteWord = captureMaster });
        var cs0 = cartridge.Cs0;
        fillMemoryArea(0x200, 0x3FF, cs0);

        var cs1 = cartridge.Cs1;
        fillMemoryArea(0x400, 0x4FF, cs1);

        ISaturnABusDevice cs2 = peripherals.Cs2;
        Func<uint, byte> readCs2Byte = cartridge.Cs2.ReadByte;
        Action<uint, byte> writeCs2Byte = cartridge.Cs2.WriteByte;
        if (peripherals.Ygr is SaturnYgrBus ygr)
        {
            fillMemoryArea(0x580, 0x58F, new MemoryHandlers(
                readCs2Byte, writeCs2Byte,
                ygr.ABusReadWord, ygr.ABusWriteWord, ygr.ABusReadLong, ygr.ABusWriteLong));
        }
        else
        {
            fillMemoryArea(0x580, 0x58F, new MemoryHandlers(
                readCs2Byte, writeCs2Byte,
                cs2.ReadWord, cs2.WriteWord, cs2.ReadLong, cs2.WriteLong));
        }

        fillMemoryArea(0x5A0, 0x5AF, peripherals.SoundRam);
        fillMemoryArea(0x5B0, 0x5BF, peripherals.Scsp);
        Vdp1 vdp1 = peripherals.Vdp1;
        fillMemoryArea(0x5C0, 0x5C7, new MemoryHandlers(
            vdp1.RamReadByte, vdp1.RamWriteByte,
            vdp1.RamReadWord, vdp1.RamWriteWord,
            vdp1.RamReadLong, vdp1.RamWriteLong));
        fillMemoryArea(0x5C8, 0x5CF, new MemoryHandlers(
            vdp1.FrameBufferReadByte, vdp1.FrameBufferWriteByte,
            vdp1.FrameBufferReadWord, vdp1.FrameBufferWriteWord,
            vdp1.FrameBufferReadLong, vdp1.FrameBufferWriteLong));
        fillMemoryArea(0x5D0, 0x5D7, new MemoryHandlers(
            vdp1.ReadByte, vdp1.WriteByte, vdp1.ReadWord, vdp1.WriteWord, vdp1.ReadLong, vdp1.WriteLong));
        Vdp2 vdp2 = peripherals.Vdp2;
        fillMemoryArea(0x5E0, 0x5EF, new MemoryHandlers(
            vdp2.RamReadByte, vdp2.RamWriteByte,
            vdp2.RamReadWord, vdp2.RamWriteWord,
            vdp2.RamReadLong, vdp2.RamWriteLong));
        fillMemoryArea(0x5F0, 0x5F7, new MemoryHandlers(
            vdp2.ColorRamReadByte, vdp2.ColorRamWriteByte,
            vdp2.ColorRamReadWord, vdp2.ColorRamWriteWord,
            vdp2.ColorRamReadLong, vdp2.ColorRamWriteLong));
        fillMemoryArea(0x5F8, 0x5FB, new MemoryHandlers(
            vdp2.ReadByte, vdp2.WriteByte, vdp2.ReadWord, vdp2.WriteWord, vdp2.ReadLong, vdp2.WriteLong));
        Scu scu = peripherals.Scu;
        fillMemoryArea(0x5FE, 0x5FE, new MemoryHandlers(
            scu.ReadByte, scu.WriteByte, scu.ReadWord, scu.WriteWord, scu.ReadLong, scu.WriteLong));
        fillMemoryArea(0x600, 0x7FF, new MemoryHandlers(
            HighWramMemoryReadByte, HighWramMemoryWriteByte, HighWramMemoryReadWord, HighWramMemoryWriteWord, HighWramMemoryReadLong, HighWramMemoryWriteLong));
    }
}
