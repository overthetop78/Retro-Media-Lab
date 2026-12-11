using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{

    private static byte DummyCs2ReadByte(TSh2 sh, uint address) => 0xFF;
    private static ushort DummyCs2ReadWord(TSh2 sh, uint address) => 0xFFFF;
    private static uint DummyCs2ReadLong(TSh2 sh, uint address) => 0xFFFFFFFF;
    private static void DummyCs2WriteByte(TSh2 sh, uint address, byte value) { }
    private static void DummyCs2WriteWord(TSh2 sh, uint address, ushort value) { }
    private static void DummyCs2WriteLong(TSh2 sh, uint address, uint value) { }

    public byte ReadCs2Byte(TSh2 sh, uint address) => _cs2ReadByte(sh, address);
    public void WriteCs2Byte(TSh2 sh, uint address, byte value) => _cs2WriteByte(sh, address, value);
    public ushort ReadCs2Word(TSh2 sh, uint address) => DummyCs2ReadWord(sh, address);
    public void WriteCs2Word(TSh2 sh, uint address, ushort value) => DummyCs2WriteWord(sh, address, value);
    public uint ReadCs2Long(TSh2 sh, uint address) => DummyCs2ReadLong(sh, address);
    public void WriteCs2Long(TSh2 sh, uint address, uint value) => DummyCs2WriteLong(sh, address, value);

}
