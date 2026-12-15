using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

internal sealed class SaturnScuBus(
    Sh2Bus memory,
    Action<uint, uint> notifyWrite,
    Action<int, int> raiseInterrupt) : IScuBus
{
    public byte ReadByte(uint address) => memory.MappedMemoryReadByteNocache(address);
    public ushort ReadWord(uint address) => memory.MappedMemoryReadWordNocache(address);
    public uint ReadLong(uint address) => memory.MappedMemoryReadLongNocache(address);
    public void WriteByte(uint address, byte value) => memory.MappedMemoryWriteByteNocache(address, value);
    public void WriteWord(uint address, ushort value) => memory.MappedMemoryWriteWordNocache(address, value);
    public void WriteLong(uint address, uint value) => memory.MappedMemoryWriteLongNocache(address, value);
    public void NotifyMemoryWrite(uint address, uint length) => notifyWrite(address, length);
    public void RaiseInterrupt(int vector, int level) => raiseInterrupt(vector, level);
    public bool CheckWait(uint address, int accessSize) => memory.CheckWait(address, accessSize);
}
