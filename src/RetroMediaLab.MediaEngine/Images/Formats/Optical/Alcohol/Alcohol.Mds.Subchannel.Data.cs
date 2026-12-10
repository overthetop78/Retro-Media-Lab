using System.Buffers;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using System.IO;
using IMediaRandomAccessData = RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.Alcohol;

internal sealed class AlcoholMdsSubchannelData(IMediaRandomAccessData source, long start, int stride, long sectors) : IMediaRandomAccessData
{
    private static readonly ushort[] Offsets =
    [
        0, 66, 125, 191, 100, 50, 150, 175, 8, 33, 58, 83,
        108, 133, 158, 183, 16, 41, 25, 91, 116, 141, 166, 75,
        24, 90, 149, 215, 124, 74, 174, 199, 32, 57, 82, 107,
        132, 157, 182, 207, 40, 65, 49, 115, 140, 165, 190, 99,
        48, 114, 173, 239, 148, 98, 198, 223, 56, 81, 106, 131,
        156, 181, 206, 231, 64, 89, 73, 139, 164, 189, 214, 123,
        72, 138, 197, 263, 172, 122, 222, 247, 80, 105, 130, 155,
        180, 205, 230, 255, 88, 113, 97, 163, 188, 213, 238, 147,
    ];

    public long Length => checked(sectors * 96);
    public ValueTask ReadExactlyAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        if (offset < 0 || offset > Length - destination.Length) throw new ArgumentOutOfRangeException(nameof(offset));
        if (source is FileRandomAccessData file)
        {
            byte[] buffer = ArrayPool<byte>.Shared.Rent(288);
            try
            {
                int copied = 0;
                bool leased = true;
                while (copied < destination.Length && leased)
                {
                    long frame = Math.DivRem(offset + copied, 96, out long within);
                    buffer.AsSpan(0, 288).Clear();
                    for (int i = 0; i < 3; i++)
                    {
                        long position = checked(start + (frame + i) * stride + 2352);
                        int count = (int)Math.Min(96, Math.Max(0, source.Length - position));
                        if (count > 0 && !file.TryReadLeased(position, buffer.AsMemory(i * 96, count), cancellationToken)) { leased = false; break; }
                    }
                    if (!leased) break;
                    int take = Math.Min(96 - (int)within, destination.Length - copied);
                    for (int i = 0; i < take; i++) destination.Span[copied + i] = buffer[Offsets[(int)within + i]];
                    copied += take;
                }
                if (copied == destination.Length) return ValueTask.CompletedTask;
            }
            finally { ArrayPool<byte>.Shared.Return(buffer); }
        }
        return ReadUnleasedAsync(offset, destination, cancellationToken);
    }
    private async ValueTask ReadUnleasedAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        if (offset < 0 || offset > Length - destination.Length) throw new ArgumentOutOfRangeException(nameof(offset));
        byte[] buffer = ArrayPool<byte>.Shared.Rent(288);
        try
        {
            int copied = 0;
            while (copied < destination.Length)
            {
                long frame = Math.DivRem(offset + copied, 96, out long within);
                buffer.AsSpan(0, 288).Clear();
                for (int i = 0; i < 3; i++)
                {
                    long position = checked(start + (frame + i) * stride + 2352);
                    int count = (int)Math.Min(96, Math.Max(0, source.Length - position));
                    if (count > 0) await source.ReadExactlyAsync(position, buffer.AsMemory(i * 96, count), cancellationToken).ConfigureAwait(false);
                }
                int take = Math.Min(96 - (int)within, destination.Length - copied);
                for (int i = 0; i < take; i++) destination.Span[copied + i] = buffer[Offsets[(int)within + i]];
                copied += take;
            }
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
    }
}
