using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{
    private static byte DummyCs0ReadByte(TSh2 sh, uint address) => 0xFF;
    private static ushort DummyCs0ReadWord(TSh2 sh, uint address) => 0xFFFF;
    private static uint DummyCs0ReadLong(TSh2 sh, uint address) => 0xFFFFFFFF;
    private static void DummyCs0WriteByte(TSh2 sh, uint address, byte value) { }
    private static void DummyCs0WriteWord(TSh2 sh, uint address, ushort value) { }
    private static void DummyCs0WriteLong(TSh2 sh, uint address, uint value) { }

    public byte ReadCs0Byte(TSh2 sh, uint address) => _cs0ReadByte(sh, address);
    public void WriteCs0Byte(TSh2 sh, uint address, byte value) => _cs0WriteByte(sh, address, value);
    public ushort ReadCs0Word(TSh2 sh, uint address) => _cs0ReadWord(sh, address);
    public void WriteCs0Word(TSh2 sh, uint address, ushort value) => _cs0WriteWord(sh, address, value);
    public uint ReadCs0Long(TSh2 sh, uint address) => _cs0ReadLong(sh, address);
    public void WriteCs0Long(TSh2 sh, uint address, uint value) => _cs0WriteLong(sh, address, value);

}
