using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{
    private Func<Sh2Bus, uint, ushort>[] InitializeFetchList(bool isSh1, Func<uint, ushort>? readCartridge = null, Func<uint, ushort>? readVram = null)
    {
        var fetchList = new Func<Sh2Bus, uint, ushort>[0x100];
        for (int i = 0; i < fetchList.Length; i++)
        {
            if (isSh1)
            {
                fetchList[i] = i switch
                {
                    0x00 => FetchSh1Rom,
                    0x90 => FetchSh1Dram,
                    0xF0 => FetchSh1MpegRom,
                    _ => FetchInvalid
                };
            }
            else
            {
                fetchList[i] = i switch
                {
                    0x00 => FetchBios,
                    0x02 => FetchLowWram,
                    0x20 => FetchCs0,
                    0x5C => FetchVram,
                    >= 0x60 and <= 0x6F => FetchHighWram,
                    _ => FetchInvalid
                };
            }
        }

        return fetchList;

    ushort FetchSh1Rom(Sh2Bus memory, uint address) =>
        ReadWordWordSwapped(Sh1Rom, address & 0xFFFF);

    ushort FetchSh1Dram(Sh2Bus memory, uint address) =>
        ReadWordWordSwapped(Sh1Dram, address & 0x7FFFF);

    ushort FetchSh1MpegRom(Sh2Bus memory, uint address) =>
        ReadWordWordSwapped(Sh1MpegRom, address & 0x7FFF);

    ushort FetchBios(Sh2Bus memory, uint address) =>
        memory.CacheEmulationEnabled ? memory.Read16(address) : BiosRomMemoryReadWord(address);

    ushort FetchCs0(Sh2Bus memory, uint address) =>
        memory.CacheEmulationEnabled ? memory.Read16(address) : readCartridge!(address);

    ushort FetchLowWram(Sh2Bus memory, uint address) =>
        memory.CacheEmulationEnabled ? memory.Read16(address) : LowWramMemoryReadWord(address);

    ushort FetchHighWram(Sh2Bus memory, uint address) =>
        memory.CacheEmulationEnabled ? memory.Read16(address) : HighWramMemoryReadWord(address);

    ushort FetchVram(Sh2Bus memory, uint address) =>
        readVram!(address);

    ushort FetchInvalid(Sh2Bus memory, uint address) => 0xFFFF;

    }
}
