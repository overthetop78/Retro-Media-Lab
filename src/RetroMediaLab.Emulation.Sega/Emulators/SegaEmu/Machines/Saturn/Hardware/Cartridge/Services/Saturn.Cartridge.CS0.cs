using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge
{
    private static byte DummyCs0ReadByte(uint address) => 0xFF;
    private static ushort DummyCs0ReadWord(uint address) => 0xFFFF;
    private static uint DummyCs0ReadLong(uint address) => 0xFFFFFFFF;
    private static void DummyCs0WriteByte(uint address, byte value) { }
    private static void DummyCs0WriteWord(uint address, ushort value) { }
    private static void DummyCs0WriteLong(uint address, uint value) { }

    public byte ReadCs0Byte(uint address) => _cs0ReadByte(address);
    public void WriteCs0Byte(uint address, byte value) => _cs0WriteByte(address, value);
    public ushort ReadCs0Word(uint address) => _cs0ReadWord(address);
    public void WriteCs0Word(uint address, ushort value) => _cs0WriteWord(address, value);
    public uint ReadCs0Long(uint address) => _cs0ReadLong(address);
    public void WriteCs0Long(uint address, uint value) => _cs0WriteLong(address, value);

}
