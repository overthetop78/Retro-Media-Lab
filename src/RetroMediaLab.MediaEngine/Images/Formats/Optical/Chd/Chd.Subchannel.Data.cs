using RetroMediaLab.MediaEngine.Images.Formats.Common.Chd;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using System.Buffers;
using RetroMediaLab.MediaEngine.Constants;
using IMediaRandomAccessData =
    RetroMediaLab.MediaFileSystems.Interfaces
        .IMediaRandomAccessData;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.Chd;

internal sealed class ChdSubchannelData(
    IMediaRandomAccessData source,
    long sourceOffset,
    long sectorCount,
    bool separated) : IMediaRandomAccessData
{
    private const int SubchannelSize =
        OpticalSectorConstants.SubchannelSize;

    public long Length =>
        checked(sectorCount * SubchannelSize);

    public ValueTask ReadExactlyAsync(
        long offset,
        Memory<byte> destination,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (offset < 0 ||
            offset > Length - destination.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(offset));
        }

        if (destination.IsEmpty)
            return ValueTask.CompletedTask;

        if (!separated &&
            offset % SubchannelSize == 0 &&
            destination.Length == SubchannelSize)
        {
            long frame = offset / SubchannelSize;

            return source.ReadExactlyAsync(
                checked(sourceOffset +
                    frame * ChdConstants.CdFrameSize),
                destination,
                cancellationToken);
        }

        return ReadFramesAsync(
            offset,
            destination,
            cancellationToken);
    }

    private async ValueTask ReadFramesAsync(
        long offset,
        Memory<byte> destination,
        CancellationToken cancellationToken)
    {
        byte[] buffer =
            ArrayPool<byte>.Shared.Rent(SubchannelSize);

        try
        {
            int copied = 0;

            while (copied < destination.Length)
            {
                cancellationToken.ThrowIfCancellationRequested();

                long frame = Math.DivRem(
                    offset + copied,
                    SubchannelSize,
                    out long within);

                await source.ReadExactlyAsync(
                    checked(sourceOffset +
                        frame * ChdConstants.CdFrameSize),
                    buffer.AsMemory(0, SubchannelSize),
                    cancellationToken).ConfigureAwait(false);

                int count = Math.Min(
                    SubchannelSize - (int)within,
                    destination.Length - copied);

                if (separated)
                {
                    OpticalSubchannelPw.Interleave(
                        buffer,
                        (int)within,
                        destination.Span.Slice(copied, count));
                }
                else
                {
                    buffer.AsSpan((int)within, count)
                        .CopyTo(destination.Span[copied..]);
                }

                copied += count;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }


}
