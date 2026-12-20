using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    public byte Read8(uint address)
    {
        int region = (int)((address >> 24) & 7);
        if (region == 7)
            return ReadByteWordSwapped(_itu.Ram, address & 0x1FFF);
        if (region == 5 && (address & 0x08000000) == 0)
            return ReadOnchipByte(address);
        return externalBus.Read8(address);
    }

    public ushort Read16(uint address)
    {
        int region = (int)((address >> 24) & 7);
        if (region == 7)
            return ReadWordWordSwapped(_itu.Ram, address & 0x1FFF);
        if (region == 5 && (address & 0x08000000) == 0)
            return ReadOnchipWord(address);
        return externalBus.Read16(address);
    }

    public uint Read32(uint address)
    {
        int region = (int)((address >> 24) & 7);
        if (region == 7)
            return ReadLongWordSwapped(_itu.Ram, address & 0x1FFF);
        if (region == 5 && (address & 0x08000000) == 0)
            return ReadOnchipLong(address);
        return externalBus.Read32(address);
    }
}
