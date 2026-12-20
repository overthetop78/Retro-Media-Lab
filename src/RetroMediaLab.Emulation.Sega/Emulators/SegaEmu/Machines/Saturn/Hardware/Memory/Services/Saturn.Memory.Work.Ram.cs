using MemoryHandlers = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts.Sh2MemoryHandlers;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

using RetroMediaLab.Chips.Controllers.Sega;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{
    public void ClearWorkRam()
    {
        Array.Clear(_highWram);
        Array.Clear(_lowWram);
    }

    public byte HighWramMemoryReadByte(uint address) => ReadByteWordSwapped(_highWram, address & 0xFFFFF);
    public ushort HighWramMemoryReadWord(uint address) => ReadWordWordSwapped(_highWram, address & 0xFFFFF);
    public uint HighWramMemoryReadLong(uint address) => ReadLongWordSwapped(_highWram, address & 0xFFFFF);

    public void HighWramMemoryWriteByte(uint address, byte value) => WriteByteWordSwapped(_highWram, address & 0xFFFFF, value);
    public void HighWramMemoryWriteWord(uint address, ushort value) => WriteWordWordSwapped(_highWram, address & 0xFFFFF, value);
    public void HighWramMemoryWriteLong(uint address, uint value) => WriteLongWordSwapped(_highWram, address & 0xFFFFF, value);

    public byte LowWramMemoryReadByte(uint address) => ReadByteWordSwapped(_lowWram, address & 0xFFFFF);
    public ushort LowWramMemoryReadWord(uint address) => ReadWordWordSwapped(_lowWram, address & 0xFFFFF);
    public uint LowWramMemoryReadLong(uint address) => ReadLongWordSwapped(_lowWram, address & 0xFFFFF);

    public void LowWramMemoryWriteByte(uint address, byte value) => WriteByteWordSwapped(_lowWram, address & 0xFFFFF, value);
    public void LowWramMemoryWriteWord(uint address, ushort value) => WriteWordWordSwapped(_lowWram, address & 0xFFFFF, value);
    public void LowWramMemoryWriteLong(uint address, uint value) => WriteLongWordSwapped(_lowWram, address & 0xFFFFF, value);

}
