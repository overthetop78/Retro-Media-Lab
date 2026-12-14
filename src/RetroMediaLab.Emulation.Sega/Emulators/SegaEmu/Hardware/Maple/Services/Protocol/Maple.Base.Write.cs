using System.Runtime.CompilerServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void EnsureWritable(uint length)
    {
        long remaining = DmaBufferOutEnd - DmaBufferOut;

        if (remaining < 0 || (ulong)remaining < length)
            ThrowWriteOverflow();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWriteOverflow()
    {
        throw new MapleFrameException(
            MapleFrameDiagnostics.MapleOutputBufferOverflow);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void W8(uint value)
    {
        EnsureWritable(sizeof(byte));

        *DmaBufferOut = (byte)value;

        DmaBufferOut++;
        (*DmaCountOut)++;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void W16(uint value)
    {
        EnsureWritable(sizeof(ushort));

        Unsafe.WriteUnaligned(
            DmaBufferOut, (ushort)value);

        DmaBufferOut += sizeof(ushort);
        *DmaCountOut += sizeof(ushort);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void W32(uint value)
    {
        EnsureWritable(sizeof(uint));

        Unsafe.WriteUnaligned(DmaBufferOut, value);

        DmaBufferOut += sizeof(uint);
        *DmaCountOut += sizeof(uint);
    }

    protected void WBytes(ReadOnlySpan<byte> source)
    {
        uint length = (uint)source.Length;

        EnsureWritable(length);

        source.CopyTo(
            new Span<byte>(DmaBufferOut, source.Length));

        DmaBufferOut += length;
        *DmaCountOut += length;
    }

    protected void WString(string value, uint length)
    {
        uint size = (uint)value.Length;

        if (size > length)
            throw new MapleFrameException(
                MapleFrameDiagnostics.MapleStringExceedsItsFieldLength);

        EnsureWritable(length);

        byte* destination = DmaBufferOut;

        for (int i = 0; i < value.Length; i++)
            destination[i] = (byte)value[i];

        int padding = (int)(length - size);

        if (padding != 0)
        {
            new Span<byte>(
                destination + value.Length,
                padding).Fill(MapleFrameConstants.StringPadding);
        }

        DmaBufferOut += length;
        *DmaCountOut += length;
    }
}
