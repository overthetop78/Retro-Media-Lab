using System.Runtime.CompilerServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase
{

    protected byte R8()
    {
        byte value = *DmaBufferIn++;
        DmaCountIn--;
        return value;
    }


    protected ushort R16()
    {
        ushort value = Unsafe.ReadUnaligned<ushort>(DmaBufferIn);
        DmaBufferIn += 2;
        DmaCountIn -= 2;
        return value;
    }


    protected uint R32()
    {
        uint value = Unsafe.ReadUnaligned<uint>(DmaBufferIn);
        DmaBufferIn += 4;
        DmaCountIn -= 4;
        return value;
    }


    protected void Skip(uint length)
    {
        DmaBufferIn += length;
        DmaCountIn -= length;
    }


    protected void RBytes(Span<byte> destination)
    {
        for (int i = 0; i < destination.Length; i++)
            destination[i] = R8();
    }


    protected uint ReadCount => DmaCountIn;

}
