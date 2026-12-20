using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge
{

    private static byte DummyCs2ReadByte(uint address) => 0xFF;
    private static ushort DummyCs2ReadWord(uint address) => 0xFFFF;
    private static uint DummyCs2ReadLong(uint address) => 0xFFFFFFFF;
    private static void DummyCs2WriteByte(uint address, byte value) { }
    private static void DummyCs2WriteWord(uint address, ushort value) { }
    private static void DummyCs2WriteLong(uint address, uint value) { }

    public byte ReadCs2Byte(uint address) => _cs2ReadByte(address);
    public void WriteCs2Byte(uint address, byte value) => _cs2WriteByte(address, value);
    public ushort ReadCs2Word(uint address) => DummyCs2ReadWord(address);
    public void WriteCs2Word(uint address, ushort value) => DummyCs2WriteWord(address, value);
    public uint ReadCs2Long(uint address) => DummyCs2ReadLong(address);
    public void WriteCs2Long(uint address, uint value) => DummyCs2WriteLong(address, value);

}
