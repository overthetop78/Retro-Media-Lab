using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public sealed partial class OpticalDiscSession
{
    public ValueTask ReadFrameSubchannelAsync(
        int trackIndex,
        long relativeSector,
        uint frameAddress,
        Memory<byte> destination,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        if (destination.Length !=
            OpticalSectorConstants.SubchannelSize)
        {
            throw new ArgumentException(
                OpticalPregapDiagnostics.SubchannelFrameRequired,
                nameof(destination));
        }

        OpticalTrackDescriptor track =
            _tracks[trackIndex];

        if (!track.HasStoredSubchannel(relativeSector))
        {
            WritePositionSubchannel(
                trackIndex,
                relativeSector,
                frameAddress,
                destination.Span);

            return ValueTask.CompletedTask;
        }

        int width =
            track.GetStoredSubchannelWidth(relativeSector);

        byte[]? cached;
        long cacheSector;

        if (relativeSector < 0)
        {
            cached = _cachedPregapSubchannels?[trackIndex];

            cacheSector =
                relativeSector +
                track.StoredSubchannelPregapSectors;
        }
        else
        {
            cached = _cachedSubchannels?[trackIndex];
            cacheSector = relativeSector;
        }

        if (cached is not null)
        {
            ReadOnlySpan<byte> stored = cached.AsSpan(
                checked((int)(cacheSector * width)),
                width);

            if (width ==
                OpticalSectorConstants.SubchannelSize)
            {
                stored.CopyTo(destination.Span);
            }
            else if (width == OpticalSectorConstants.Q16SubchannelSize)
            {
                InterleaveQ(stored, destination.Span);
            }
            else
            {
                throw new NotSupportedException();
            }

            return ValueTask.CompletedTask;
        }

        if (width == OpticalSectorConstants.SubchannelSize)
        {
            return track.ReadStoredSubchannelAsync(
                relativeSector,
                destination,
                cancellationToken);
        }

        if (width != OpticalSectorConstants.Q16SubchannelSize)
            throw new NotSupportedException();

        ValueTask pending =
            track.ReadStoredSubchannelAsync(
                relativeSector,
                destination[..OpticalSectorConstants.Q16SubchannelSize],
                cancellationToken);

        if (!pending.IsCompletedSuccessfully)
            return CompleteQReadAsync(pending, destination);

        pending.GetAwaiter().GetResult();

        InterleaveQInPlace(destination.Span);

        return ValueTask.CompletedTask;
    }

    private static async ValueTask CompleteQReadAsync(
        ValueTask pending,
        Memory<byte> destination)
    {
        await pending.ConfigureAwait(false);

        InterleaveQInPlace(destination.Span);
    }

    private static void InterleaveQInPlace(
        Span<byte> destination)
    {
        for (int i = 95; i >= 0; i--)
        {
            destination[i] = (byte)(
                ((destination[i >> 3] >>
                    (7 - (i & 7))) & 1) << 6);
        }
    }

    private static void InterleaveQ(
        ReadOnlySpan<byte> q,
        Span<byte> destination)
    {
        for (int i = 0; i < destination.Length; i++)
        {
            destination[i] = (byte)(
                ((q[i >> 3] >>
                    (7 - (i & 7))) & 1) << 6);
        }
    }
}
