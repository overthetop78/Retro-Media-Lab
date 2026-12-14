using System.Runtime.CompilerServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void EnsureReadable(uint length)
    {
        if (length > DmaCountIn)
            ThrowReadOverflow();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowReadOverflow()
    {
        throw new MapleFrameException(
            MapleFrameDiagnostics.MapleInputBufferOverflow);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected byte R8()
    {
        EnsureReadable(sizeof(byte));

        byte value = *DmaBufferIn;

        DmaBufferIn++;
        DmaCountIn--;

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected ushort R16()
    {
        EnsureReadable(sizeof(ushort));

        ushort value =
            Unsafe.ReadUnaligned<ushort>(DmaBufferIn);

        DmaBufferIn += sizeof(ushort);
        DmaCountIn -= sizeof(ushort);

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected uint R32()
    {
        EnsureReadable(sizeof(uint));

        uint value =
            Unsafe.ReadUnaligned<uint>(DmaBufferIn);

        DmaBufferIn += sizeof(uint);
        DmaCountIn -= sizeof(uint);

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void Skip(uint length)
    {
        EnsureReadable(length);

        DmaBufferIn += length;
        DmaCountIn -= length;
    }

    protected void RBytes(Span<byte> destination)
    {
        uint length = (uint)destination.Length;

        EnsureReadable(length);

        new ReadOnlySpan<byte>(
            DmaBufferIn,
            destination.Length).CopyTo(destination);

        DmaBufferIn += length;
        DmaCountIn -= length;
    }

    protected uint ReadCount => DmaCountIn;
}
