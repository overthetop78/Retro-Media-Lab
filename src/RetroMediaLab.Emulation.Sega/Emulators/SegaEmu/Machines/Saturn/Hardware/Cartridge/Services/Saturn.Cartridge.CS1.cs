using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge
{

    private static byte DummyCs1ReadByte(uint address) => 0xFF;
    private static ushort DummyCs1ReadWord(uint address) => 0xFFFF;
    private static uint DummyCs1ReadLong(uint address) => 0xFFFFFFFF;
    private static void DummyCs1WriteByte(uint address, byte value) { }
    private static void DummyCs1WriteWord(uint address, ushort value) { }
    private static void DummyCs1WriteLong(uint address, uint value) { }

    public byte ReadCs1Byte(uint address) => _cs1.Cs1ReadByte(address);
    public void WriteCs1Byte(uint address, byte value) => _cs1.Cs1WriteByte(address, value);
    public ushort ReadCs1Word(uint address) => _cs1.Cs1ReadWord(address);
    public void WriteCs1Word(uint address, ushort value) => _cs1.Cs1WriteWord(address, value);
    public uint ReadCs1Long(uint address) => _cs1.Cs1ReadLong(address);
    public void WriteCs1Long(uint address, uint value) => _cs1.Cs1WriteLong(address, value);

}
