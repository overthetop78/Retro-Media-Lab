using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

internal sealed class SaturnScuBus(
    Sh2MemoryHandlers memory,
    Func<uint, int, bool> checkWait,
    Action<uint, uint> notifyWrite,
    Action<int, int> raiseInterrupt) : IScuBus
{
    public byte ReadByte(uint address) => memory.ReadByte(address);
    public ushort ReadWord(uint address) => memory.ReadWord(address);
    public uint ReadLong(uint address) => memory.ReadLong(address);
    public void WriteByte(uint address, byte value) => memory.WriteByte(address, value);
    public void WriteWord(uint address, ushort value) => memory.WriteWord(address, value);
    public void WriteLong(uint address, uint value) => memory.WriteLong(address, value);
    public void NotifyMemoryWrite(uint address, uint length) => notifyWrite(address, length);
    public void RaiseInterrupt(int vector, int level) => raiseInterrupt(vector, level);
    public bool CheckWait(uint address, int accessSize) => checkWait(address, accessSize);
}
