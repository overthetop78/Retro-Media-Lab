using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;
using MemoryHandlers = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts.Sh2MemoryHandlers;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

using RetroMediaLab.Chips.Controllers.Sega;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{
    public void MappedMemoryInit(
        Sh2Bus master, Sh2Bus slave,
        (MemoryHandlers Cs0, MemoryHandlers Cs1, MemoryHandlers Cs2) cartridge, Peripherals peripherals,
        Action<uint, ushort> captureMaster, Action<uint, ushort> captureSlave,
        ISh7034? sh1, Action<uint, uint>? notifySh1Write = null, object? cpuBusGate = null)
    {
        peripherals.Scu.DmaMemory = CreateScuDmaMemory(peripherals);
        MapSh2(master);
        MapSh2(slave);
        Func<uint, int, bool> checkABusWait = peripherals.Ygr is SaturnYgrBus activeYgr
            ? activeYgr.CheckABusWait
            : static (_, _) => false;
        if (cpuBusGate is not null)
        {
            var readWait = checkABusWait;
            checkABusWait = (address, size) =>
            {
                lock (cpuBusGate) return readWait(address, size);
            };
        }
        var externalBus = new Sh2ExternalBusConnections(
            address => master.ReadCacheRefill(address),
            (address, data, read, size) => master.DmaAccess(address, data, read, size),
            0x0FF00000, 0x05800000);
        master.Initialize(externalBus, checkABusWait, 0x0FF00000, 0x05800000);
        var slaveExternalBus = new Sh2ExternalBusConnections(
            address => slave.ReadCacheRefill(address),
            (address, data, read, size) => slave.DmaAccess(address, data, read, size),
            0x0FF00000, 0x05800000);
        slave.Initialize(slaveExternalBus, checkABusWait, 0x0FF00000, 0x05800000);

        if (peripherals.Ygr is not null)
        {
            ArgumentNullException.ThrowIfNull(sh1);
            ArgumentNullException.ThrowIfNull(notifySh1Write);
            sh1.ConfigureCpu(new Sh7034CpuConnections(
                CreateSh1FetchList(), notifySh1Write, externalBus.ReadCacheRefill,
                externalBus.DmaAccess, checkABusWait,
                master.ReadDivisionInterruptPriority, 0x0FF00000, 0x05800000));
        }

        void MapSh2(Sh2Bus space)
        {
            void FillMemoryArea(int start, int end, MemoryHandlers handlers)
                => space.FillMemoryArea(start, end, CoordinateCpuBus(handlers, cpuBusGate));
            space.InstructionFetchList = InitializeFetchList(cartridge.Cs0.ReadWord, peripherals.Vdp1.RamReadWord);
            space.ReadCacheRefill = address => ReadCacheRefill(peripherals, cartridge, address);
            space.DmaAccess = (address, data, read, size) => AccessDma(captureMaster, captureSlave, peripherals, cartridge, address, data, read, size);
            CoordinateCpuFetch(space, cpuBusGate);
            MapCpuMemory(FillMemoryArea, cartridge, peripherals, captureMaster, captureSlave);
        }
    }

}
