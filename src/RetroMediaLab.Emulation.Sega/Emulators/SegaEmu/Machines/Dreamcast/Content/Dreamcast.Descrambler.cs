using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.Buffers;
using System.Numerics;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastDescramblerConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastDescrambler
{
    private static void DescrambleChunk(ref ReadOnlySpan<byte> source, Span<byte> destination,
        int size, Span<int> indices, ref uint seed)
    {
        size /= BlockSize;
        for (int i = 0; i < size; i++)
            indices[i] = i;

        for (int i = size - 1; i >= 0; i--)
        {
            seed = (seed * SeedMultiplier + SeedIncrement) & SeedMask;
            uint indexValue = (seed + IndexBias) & IndexMask;
            int replacement = (int)((indexValue * (uint)i) >> IndexShift);
            (indices[i], indices[replacement]) = (indices[replacement], indices[i]);
            source[..BlockSize].CopyTo(destination.Slice(BlockSize * indices[i], BlockSize));
            source = source[BlockSize..];
        }
    }

    internal static void Descramble(ReadOnlySpan<byte> source, Span<byte> destination)
    {
        int size = source.Length;
        if (destination.Length < size)
            throw new ArgumentException(ErrorMessages.DestinationTooShort(), nameof(destination));
        if (source.Overlaps(destination))
            throw new ArgumentException(ErrorMessages.OverlappingBuffers(), nameof(destination));

        if (size < BlockSize)
        {
            source.CopyTo(destination);
            return;
        }

        uint seed = (uint)size & IndexMask;
        int maximumChunkSize = 1 << BitOperations.Log2((uint)Math.Min(size, MaximumChunkSize));
        int[] indices = ArrayPool<int>.Shared.Rent(maximumChunkSize / BlockSize);
        try
        {
            for (int chunkSize = maximumChunkSize; chunkSize >= BlockSize; chunkSize >>= 1)
            {
                while (size >= chunkSize)
                {
                    DescrambleChunk(ref source, destination, chunkSize, indices, ref seed);
                    size -= chunkSize;
                    destination = destination[chunkSize..];
                }
            }
            if (size != 0)
                source[..size].CopyTo(destination);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(indices);
        }
    }
}