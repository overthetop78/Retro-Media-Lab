using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{

    private static byte DummyCs1ReadByte(TSh2 sh, uint address) => 0xFF;
    private static ushort DummyCs1ReadWord(TSh2 sh, uint address) => 0xFFFF;
    private static uint DummyCs1ReadLong(TSh2 sh, uint address) => 0xFFFFFFFF;
    private static void DummyCs1WriteByte(TSh2 sh, uint address, byte value) { }
    private static void DummyCs1WriteWord(TSh2 sh, uint address, ushort value) { }
    private static void DummyCs1WriteLong(TSh2 sh, uint address, uint value) { }

    public byte ReadCs1Byte(TSh2 sh, uint address) => _cs1.Cs1ReadByte(sh, address);
    public void WriteCs1Byte(TSh2 sh, uint address, byte value) => _cs1.Cs1WriteByte(sh, address, value);
    public ushort ReadCs1Word(TSh2 sh, uint address) => _cs1.Cs1ReadWord(sh, address);
    public void WriteCs1Word(TSh2 sh, uint address, ushort value) => _cs1.Cs1WriteWord(sh, address, value);
    public uint ReadCs1Long(TSh2 sh, uint address) => _cs1.Cs1ReadLong(sh, address);
    public void WriteCs1Long(TSh2 sh, uint address, uint value) => _cs1.Cs1WriteLong(sh, address, value);

}
