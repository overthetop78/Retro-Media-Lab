using System.Buffers;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static partial class DreamcastDescrambler
{
    private const int MaxChunk = 2 * 1024 * 1024;

    private static uint Next(ref uint seed)
    {
        seed = (seed * 2109 + 9273) & 0x7fff;
        return (seed + 0xc000) & 0xffff;
    }

    private static void LoadChunk(ref ReadOnlySpan<byte> source, Span<byte> destination,
        int size, Span<int> indices, ref uint seed)
    {
        Sh4Machine.Verify(size <= MaxChunk);
        size /= 32;
        for (int i = 0; i < size; i++)
            indices[i] = i;

        for (int i = size - 1; i >= 0; i--)
        {
            int replacement = (int)((Next(ref seed) * (uint)i) >> 16);
            (indices[i], indices[replacement]) = (indices[replacement], indices[i]);
            source[..32].CopyTo(destination.Slice(32 * indices[i], 32));
            source = source[32..];
        }
    }

    internal static partial void Descramble(ReadOnlySpan<byte> source, Span<byte> destination, uint size)
    {
        uint seed = size & 0xffff;
        int[] indices = ArrayPool<int>.Shared.Rent(MaxChunk / 32);
        try
        {
            for (int chunkSize = MaxChunk; chunkSize >= 32; chunkSize >>= 1)
            {
                while (size >= chunkSize)
                {
                    LoadChunk(ref source, destination, chunkSize, indices, ref seed);
                    size -= (uint)chunkSize;
                    destination = destination[chunkSize..];
                }
            }
            if (size != 0)
                source[..(int)size].CopyTo(destination);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(indices);
        }
    }
}