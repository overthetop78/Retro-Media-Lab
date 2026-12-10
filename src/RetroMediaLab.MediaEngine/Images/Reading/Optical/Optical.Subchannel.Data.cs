using System.Buffers;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using IMediaRandomAccessData = RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData;
namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

/// <summary>Projects separated P-W bytes to the interleaved runtime representation.</summary>
internal sealed class OpticalSubchannelData(IMediaRandomAccessData source) : IMediaRandomAccessData
{
    internal IMediaRandomAccessData Source => source;
    public long Length => source.Length;
    public ValueTask ReadExactlyAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        if (offset < 0 || offset > Length - destination.Length) throw new ArgumentOutOfRangeException(nameof(offset));
        if (source is FileRandomAccessData file)
        {
            byte[] buffer = ArrayPool<byte>.Shared.Rent(96);
            try
            {
                int copied = 0;
                while (copied < destination.Length)
                {
                    long frame = Math.DivRem(offset + copied, 96, out long within);
                    if (!file.TryReadLeased(frame * 96, buffer.AsMemory(0, 96), cancellationToken)) break;
                    int count = Math.Min(96 - (int)within, destination.Length - copied);
                    Interleave(buffer, (int)within, destination.Span.Slice(copied, count));
                    copied += count;
                }
                if (copied == destination.Length) return ValueTask.CompletedTask;
            }
            finally { ArrayPool<byte>.Shared.Return(buffer); }
        }
        return ReadUnleasedAsync(offset, destination, cancellationToken);
    }
    private static void Interleave(ReadOnlySpan<byte> buffer, int within, Span<byte> destination)
    {
        for (int i = 0; i < destination.Length; i++)
        {
            int bit = within + i, value = 0;
            for (int channel = 0; channel < 8; channel++) value |= ((buffer[channel * 12 + (bit >> 3)] >> (7 - (bit & 7))) & 1) << (7 - channel);
            destination[i] = (byte)value;
        }
    }
    private async ValueTask ReadUnleasedAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        if (offset < 0 || offset > Length - destination.Length) throw new ArgumentOutOfRangeException(nameof(offset));
        byte[] buffer = ArrayPool<byte>.Shared.Rent(96);
        try
        {
            int copied = 0;
            while (copied < destination.Length)
            {
                long frame = Math.DivRem(offset + copied, 96, out long within);
                await source.ReadExactlyAsync(frame * 96, buffer.AsMemory(0, 96), cancellationToken).ConfigureAwait(false);
                int count = Math.Min(96 - (int)within, destination.Length - copied);
                Interleave(buffer, (int)within, destination.Span.Slice(copied, count));
                copied += count;
            }
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
    }
}
