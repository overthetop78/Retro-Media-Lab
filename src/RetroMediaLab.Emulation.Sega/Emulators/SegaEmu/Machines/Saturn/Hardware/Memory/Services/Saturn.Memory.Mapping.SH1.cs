using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Services;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;
using RetroMediaLab.Chips.Controllers.Sega;
using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
public sealed partial class SaturnMemory
{
    public ISh7034 CreateSh7034(SaturnYgrBus ygr) => new Sh7034<Sh1ExternalBus>(new(this, ygr), ygr.Chip.DreqAsserted, ClearSh1Dram);

    private Func<uint, ushort>[] CreateSh1FetchList()
    {
        var fetch = new Func<uint, ushort>[byte.MaxValue + 1];
        for (int page = 0; page < fetch.Length; page++)
            fetch[page] = page switch
            {
                0x00 => address => ReadWordWordSwapped(Sh1Rom, address & 0xFFFF),
                0x90 => address => ReadWordWordSwapped(Sh1Dram, address & 0x7FFFF),
                0xF0 => address => ReadWordWordSwapped(Sh1MpegRom, address & 0x7FFF),
                _ => static _ => 0xFFFF
            };
        return fetch;
    }
    public void ClearSh1Dram() => Sh1Dram.Clear();
    private readonly struct Sh1ExternalBus(SaturnMemory memory, SaturnYgrBus ygr) : ISh2Bus
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte Read8(uint address)
        {
            bool a27 = (address & 0x08000000) != 0;
            switch ((address >> 24) & 7)
            {
                case 0: return ReadByteWordSwapped(memory.Sh1Rom, address & 0xFFFF);
                case 1 when a27: return ReadByteWordSwapped(memory.Sh1Dram, address & 0x7FFFF);
                case 2 or 3 or 4 when a27: return ygr.Sh1ReadByte(address);
                case 6 when a27: return ReadByteWordSwapped(memory.Sh1MpegRom, address & 0x7FFFF);
            }
            Debug.Fail("Unmapped SH-1 memory read.");
            return 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ushort Read16(uint address)
        {
            bool a27 = (address & 0x08000000) != 0;
            switch ((address >> 24) & 7)
            {
                case 0: return ReadWordWordSwapped(memory.Sh1Rom, address & 0xFFFF);
                case 1 when a27: return ReadWordWordSwapped(memory.Sh1Dram, address & 0x7FFFF);
                case 2 or 3 or 4 when a27: return ygr.Sh1ReadWord(address);
                case 6 when a27: return ReadWordWordSwapped(memory.Sh1MpegRom, address & 0x7FFFF);
            }
            Debug.Fail("Unmapped SH-1 memory read.");
            return 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint Read32(uint address)
        {
            bool a27 = (address & 0x08000000) != 0;
            switch ((address >> 24) & 7)
            {
                case 0: return ReadLongWordSwapped(memory.Sh1Rom, address & 0xFFFF);
                case 1 when a27: return ReadLongWordSwapped(memory.Sh1Dram, address & 0x7FFFF);
                case 2 or 3 or 4 when a27: return ygr.Sh1ReadLong(address);
                case 6 when a27: return ReadLongWordSwapped(memory.Sh1MpegRom, address & 0x7FFFF);
            }
            return 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Write8(uint address, byte data)
        {
            bool a27 = (address & 0x08000000) != 0;
            switch ((address >> 24) & 7)
            {
                case 1 when a27: WriteByteWordSwapped(memory.Sh1Dram, address & 0x7FFFF, data); return;
                case 2 or 3 or 4 when a27: ygr.Sh1WriteByte(address, data); return;
                case 6 when a27: return;
            }
            Debug.Fail("Unmapped SH-1 memory write.");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Write16(uint address, ushort data)
        {
            bool a27 = (address & 0x08000000) != 0;
            switch ((address >> 24) & 7)
            {
                case 1 when a27: WriteWordWordSwapped(memory.Sh1Dram, address & 0x7FFFF, data); return;
                case 2 or 3 or 4 when a27: ygr.Sh1WriteWord(address, data); return;
                case 6 when a27: return;
            }
            Debug.Fail("Unmapped SH-1 memory write.");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Write32(uint address, uint data)
        {
            bool a27 = (address & 0x08000000) != 0;
            switch ((address >> 24) & 7)
            {
                case 1 when a27: WriteLongWordSwapped(memory.Sh1Dram, address & 0x7FFFF, data); return;
                case 2 or 3 or 4 when a27: ygr.Sh1WriteLong(address, data); return;
                case 6 when a27: return;
            }
        }

    }
}
