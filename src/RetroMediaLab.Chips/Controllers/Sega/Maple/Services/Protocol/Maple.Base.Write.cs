using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

public abstract unsafe partial class MapleBase
{

    protected void W8(uint value)
    {
        *DmaBufferOut = (byte)value;
        DmaBufferOut++;
        (*DmaCountOut)++;
    }


    protected void W16(uint value)
    {
        Unsafe.WriteUnaligned(DmaBufferOut, (ushort)value);
        DmaBufferOut += 2;
        *DmaCountOut += 2;
    }


    protected void W32(uint value)
    {
        Unsafe.WriteUnaligned(DmaBufferOut, value);
        DmaBufferOut += 4;
        *DmaCountOut += 4;
    }


    protected void WBytes(ReadOnlySpan<byte> source)
    {
        foreach (byte value in source)
            W8(value);
    }


    protected void WString(string value, uint length)
    {
        uint size = (uint)value.Length;
        Sh4HostRuntime.Verify(length >= size, "length >= size");
        length -= size;
        foreach (char character in value)
            W8(character);
        while (length-- != 0)
            W8(' ');
    }

}
