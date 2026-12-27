using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory.SaturnMemoryImage;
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
    public byte BiosRomMemoryReadByte(uint address) => ReadByteWordSwapped(_biosRom, address & 0x7FFFF);
    public ushort BiosRomMemoryReadWord(uint address) => ReadWordWordSwapped(_biosRom, address & 0x7FFFF);
    public uint BiosRomMemoryReadLong(uint address) => ReadLongWordSwapped(_biosRom, address & 0x7FFFF);

    public void BiosRomMemoryWriteByte(uint address, byte value) { }
    public void BiosRomMemoryWriteWord(uint address, ushort value) { }
    public void BiosRomMemoryWriteLong(uint address, uint value) { }

    public bool LoadBios(Stream? image) => Load(_biosRom, SaturnMemoryImageLayout.WordSwapped, image);
}
