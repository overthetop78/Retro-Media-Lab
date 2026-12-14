using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = FrameCapacity)]
public unsafe partial struct MapleMessage
{
    public byte Command;
    public byte Destination;
    public byte Origin;
    public byte Size;

    public fixed byte Data[PayloadCapacity];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly uint GetDataSize()
        => (uint)Size * sizeof(uint);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void PushData<T>(T value) where T : unmanaged
    {
        if (sizeof(T) < sizeof(uint))
            throw new ArgumentException(
                MapleFrameDiagnostics.MapleDataMustContainAtLeastOneWord);

        PushData(new ReadOnlySpan<byte>(&value, sizeof(T)));
    }

    public void PushData(ReadOnlySpan<byte> source)
    {
        int offset = Size * sizeof(uint);

        if (source.Length > PayloadCapacity - offset)
            throw new ArgumentOutOfRangeException(nameof(source));

        int end = offset + source.Length;
        int alignedEnd = (end + MapleFrameConstants.WordAlignmentMask) & ~MapleFrameConstants.WordAlignmentMask;

        fixed (byte* data = Data)
        {
            source.CopyTo(
                new Span<byte>(data + offset, source.Length));

            if (alignedEnd != end)
            {
                new Span<byte>(
                    data + end,
                    alignedEnd - end).Clear();
            }
        }

        Size = (byte)(alignedEnd / sizeof(uint));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T ReadData<T>(int index = 0) where T : unmanaged
    {
        int count = Size * sizeof(uint) / sizeof(T);

        if ((uint)index >= (uint)count)
            throw new ArgumentOutOfRangeException(nameof(index));

        fixed (byte* data = Data)
            return Unsafe.ReadUnaligned<T>(
                data + index * sizeof(T));
    }
}
