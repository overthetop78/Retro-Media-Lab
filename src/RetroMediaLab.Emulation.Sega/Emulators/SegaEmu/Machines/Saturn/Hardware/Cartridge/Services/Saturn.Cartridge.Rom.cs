using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{

    private byte ROM16MBITCs0ReadByte(TSh2 sh, uint address)
    {
        return ReadByteBigEndian(_rom, address & 0x1FFFFF);
    }

    private ushort ROM16MBITCs0ReadWord(TSh2 sh, uint address)
    {
        return ReadWordBigEndian(_rom, address & 0x1FFFFF);
    }

    private uint ROM16MBITCs0ReadLong(TSh2 sh, uint address)
    {
        return ReadLongBigEndian(_rom, address & 0x1FFFFF);
    }

    private void ROM16MBITCs0WriteByte(TSh2 sh, uint address, byte value)
    {
        WriteByteBigEndian(_rom, address & 0x1FFFFF, value);
    }

    private void ROM16MBITCs0WriteWord(TSh2 sh, uint address, ushort value)
    {
        WriteWordBigEndian(_rom, address & 0x1FFFFF, value);
    }

    private void ROM16MBITCs0WriteLong(TSh2 sh, uint address, uint value)
    {
        WriteLongBigEndian(_rom, address & 0x1FFFFF, value);
    }

}
