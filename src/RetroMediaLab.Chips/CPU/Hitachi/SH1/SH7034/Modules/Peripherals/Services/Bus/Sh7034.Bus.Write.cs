using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    public void Write8(uint address, byte data)
    {
        int region = (int)((address >> 24) & 7);
        if (region == 7)
        {
            WriteByteWordSwapped(_itu.Ram, address & 0x1FFF, data);
            return;
        }

        if (region == 5 && (address & 0x08000000) == 0)
        {
            WriteOnchipByte(address, data);
            return;
        }

        externalBus.Write8(address, data);
    }

    public void Write16(uint address, ushort data)
    {
        int region = (int)((address >> 24) & 7);
        if (region == 7)
        {
            WriteWordWordSwapped(_itu.Ram, address & 0x1FFF, data);
            return;
        }

        if (region == 5 && (address & 0x08000000) == 0)
        {
            WriteOnchipWord(address, data);
            return;
        }

        externalBus.Write16(address, data);
    }

    public void Write32(uint address, uint data)
    {
        int region = (int)((address >> 24) & 7);
        if (region == 7)
        {
            WriteLongWordSwapped(_itu.Ram, address & 0x1FFF, data);
            return;
        }

        if (region == 5 && (address & 0x08000000) == 0)
        {
            WriteOnchipLong(address, data);
            return;
        }

        externalBus.Write32(address, data);
    }
}
