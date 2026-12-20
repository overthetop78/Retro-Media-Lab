using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;
using MemoryHandlers = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Bus.MemoryHandlers;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

using RetroMediaLab.Chips.Controllers.Sega;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{
    public void MappedMemoryInit<TSh2>(
        Sh2Bus master, TSh2 masterContext,
        Sh2Bus slave, TSh2 slaveContext,
        Func<TSh2, (MemoryHandlers Cs0, MemoryHandlers Cs1, MemoryHandlers Cs2)> cartridgeHandlers, Peripherals peripherals,
        Sh2Bus? sh1)
    {
        peripherals.Scu.DmaMemory = CreateScuDmaMemory(peripherals);
        MapSh2(master, masterContext);
        MapSh2(slave, slaveContext);
        master.CaptureDmaSlave = () => slave.InputCaptureWriteWord(0, 0);
        master.ReadDivisionInterruptPriority = () => master.Core.DivisionInterruptPriority;
        slave.ReadDivisionInterruptPriority = () => master.Core.DivisionInterruptPriority;
        Func<uint, int, bool> checkABusWait = peripherals.Ygr is SaturnYgrBus activeYgr
            ? activeYgr.CheckABusWait
            : static (_, _) => false;
        var externalBus = new Sh2ExternalBusConnections(
            address => master.ReadCacheRefill(address),
            (address, data, read, size) => master.DmaAccess(address, data, read, size),
            0x0FF00000, 0x05800000);
        master.Initialize(externalBus, checkABusWait, 0x0FF00000, 0x05800000);
        slave.Initialize(externalBus, checkABusWait, 0x0FF00000, 0x05800000);

        if (peripherals.Ygr is not null)
        {
            sh1!.ReadDivisionInterruptPriority = () => master.Core.DivisionInterruptPriority;
            sh1!.InstructionFetchList = InitializeFetchList(true);
            sh1.FillMemoryArea(0x000, 0xFFF, Unhandled);
            sh1.Initialize(externalBus, checkABusWait, 0x0FF00000, 0x05800000);
        }

        void MapSh2(Sh2Bus space, TSh2 sh)
        {
            var cartridge = cartridgeHandlers(sh);
            space.InstructionFetchList = InitializeFetchList(false, cartridge.Cs0.ReadWord, peripherals.Vdp1.RamReadWord);
            space.ReadCacheRefill = address => ReadCacheRefill(peripherals, cartridge, address);
            space.DmaAccess = (address, data, read, size) => AccessDma(space, peripherals, cartridge, address, data, read, size);
            space.FillMemoryArea(0x000, 0xFFF, Unhandled);
            space.FillMemoryArea(0x000, 0x00F, new MemoryHandlers(
                BiosRomMemoryReadByte, BiosRomMemoryWriteByte, BiosRomMemoryReadWord, BiosRomMemoryWriteWord, BiosRomMemoryReadLong, BiosRomMemoryWriteLong));
            Smpc smpc = peripherals.Smpc;
            space.FillMemoryArea(0x010, 0x017, new MemoryHandlers(
                smpc.ReadByte, smpc.WriteByte, smpc.ReadWord, smpc.WriteWord, smpc.ReadLong, smpc.WriteLong));
            space.FillMemoryArea(0x018, 0x01F, new MemoryHandlers(
                BupRamMemoryReadByte, BupRamMemoryWriteByte, BupRamMemoryReadWord, BupRamMemoryWriteWord, BupRamMemoryReadLong, BupRamMemoryWriteLong));
            space.FillMemoryArea(0x020, 0x02F, new MemoryHandlers(
                LowWramMemoryReadByte, LowWramMemoryWriteByte, LowWramMemoryReadWord, LowWramMemoryWriteWord, LowWramMemoryReadLong, LowWramMemoryWriteLong));
            space.FillMemoryArea(0x100, 0x17F, Unhandled with { WriteWord = slave.InputCaptureWriteWord });
            space.FillMemoryArea(0x180, 0x1FF, Unhandled with { WriteWord = master.InputCaptureWriteWord });
            var cs0 = cartridge.Cs0;
            space.FillMemoryArea(0x200, 0x3FF, cs0);

            var cs1 = cartridge.Cs1;
            space.FillMemoryArea(0x400, 0x4FF, cs1);

            ISaturnABusDevice cs2 = peripherals.Cs2;
            Func<uint, byte> readCs2Byte = cartridge.Cs2.ReadByte;
            Action<uint, byte> writeCs2Byte = cartridge.Cs2.WriteByte;
            if (peripherals.Ygr is SaturnYgrBus ygr)
            {
                space.FillMemoryArea(0x580, 0x58F, new MemoryHandlers(
                    readCs2Byte, writeCs2Byte,
                    ygr.ABusReadWord, ygr.ABusWriteWord, ygr.ABusReadLong, ygr.ABusWriteLong));
            }
            else
            {
                space.FillMemoryArea(0x580, 0x58F, new MemoryHandlers(
                    readCs2Byte, writeCs2Byte,
                    cs2.ReadWord, cs2.WriteWord, cs2.ReadLong, cs2.WriteLong));
            }

            space.FillMemoryArea(0x5A0, 0x5AF, peripherals.SoundRam);
            space.FillMemoryArea(0x5B0, 0x5BF, peripherals.Scsp);
            Vdp1 vdp1 = peripherals.Vdp1;
            space.FillMemoryArea(0x5C0, 0x5C7, new MemoryHandlers(
                vdp1.RamReadByte, vdp1.RamWriteByte,
                vdp1.RamReadWord, vdp1.RamWriteWord,
                vdp1.RamReadLong, vdp1.RamWriteLong));
            space.FillMemoryArea(0x5C8, 0x5CF, new MemoryHandlers(
                vdp1.FrameBufferReadByte, vdp1.FrameBufferWriteByte,
                vdp1.FrameBufferReadWord, vdp1.FrameBufferWriteWord,
                vdp1.FrameBufferReadLong, vdp1.FrameBufferWriteLong));
            space.FillMemoryArea(0x5D0, 0x5D7, new MemoryHandlers(
                vdp1.ReadByte, vdp1.WriteByte, vdp1.ReadWord, vdp1.WriteWord, vdp1.ReadLong, vdp1.WriteLong));
            Vdp2 vdp2 = peripherals.Vdp2;
            space.FillMemoryArea(0x5E0, 0x5EF, new MemoryHandlers(
                vdp2.RamReadByte, vdp2.RamWriteByte,
                vdp2.RamReadWord, vdp2.RamWriteWord,
                vdp2.RamReadLong, vdp2.RamWriteLong));
            space.FillMemoryArea(0x5F0, 0x5F7, new MemoryHandlers(
                vdp2.ColorRamReadByte, vdp2.ColorRamWriteByte,
                vdp2.ColorRamReadWord, vdp2.ColorRamWriteWord,
                vdp2.ColorRamReadLong, vdp2.ColorRamWriteLong));
            space.FillMemoryArea(0x5F8, 0x5FB, new MemoryHandlers(
                vdp2.ReadByte, vdp2.WriteByte, vdp2.ReadWord, vdp2.WriteWord, vdp2.ReadLong, vdp2.WriteLong));
            Scu scu = peripherals.Scu;
            space.FillMemoryArea(0x5FE, 0x5FE, new MemoryHandlers(
                scu.ReadByte, scu.WriteByte, scu.ReadWord, scu.WriteWord, scu.ReadLong, scu.WriteLong));
            space.FillMemoryArea(0x600, 0x7FF, new MemoryHandlers(
                HighWramMemoryReadByte, HighWramMemoryWriteByte, HighWramMemoryReadWord, HighWramMemoryWriteWord, HighWramMemoryReadLong, HighWramMemoryWriteLong));
        }
    }

}
