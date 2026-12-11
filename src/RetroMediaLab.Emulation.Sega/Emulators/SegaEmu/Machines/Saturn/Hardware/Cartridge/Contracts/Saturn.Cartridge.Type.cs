using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{

    public enum CartridgeType
    {
        None = 0,
        ActionReplay = 1,
        BackupRam4Mbit = 2,
        BackupRam8Mbit = 3,
        BackupRam16Mbit = 4,
        BackupRam32Mbit = 5,
        Dram8Mbit = 6,
        Dram32Mbit = 7,
        Netlink = 8,
        Rom16Mbit = 9,
        JapaneseModem = 10,
        UsbDevelopment = 11
    }

}
