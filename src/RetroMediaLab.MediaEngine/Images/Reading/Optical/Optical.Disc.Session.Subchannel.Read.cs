using RetroMediaLab.MediaEngine.Contracts;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public sealed partial class OpticalDiscSession
{
    public ValueTask ReadFrameSubchannelAsync(int trackIndex, long relativeSector, uint frameAddress,
        Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        if (destination.Length != 96) throw new ArgumentException("96 subchannel bytes are required.", nameof(destination));
        OpticalTrackDescriptor track = _tracks[trackIndex];
        if (relativeSector < -track.StoredPregapSectors || relativeSector >= track.SectorCount || !track.HasSubchannels)
        {
            WritePositionSubchannel(trackIndex, relativeSector, frameAddress, destination.Span);
            return ValueTask.CompletedTask;
        }
        int width = track.SubchannelBytesPerSector;
        if (relativeSector >= 0 && _cachedSubchannels is { } cached && cached[trackIndex] is { } data)
        {
            var bytes = data.AsSpan(checked((int)(relativeSector * width)), width);
            if (width == 96) bytes.CopyTo(destination.Span);
            else if (width == 16) InterleaveQ(bytes, destination.Span);
            else throw new NotSupportedException("Unsupported subchannel width.");
            return ValueTask.CompletedTask;
        }
        long offset = track.SubchannelSourceOffset + relativeSector * track.SubchannelStride;
        if (width == 96) return track.SubchannelSource!.ReadExactlyAsync(offset, destination, cancellationToken);
        if (width != 16) throw new NotSupportedException("Unsupported subchannel width.");
        ValueTask pending = track.SubchannelSource!.ReadExactlyAsync(offset, destination[..16], cancellationToken);
        if (!pending.IsCompletedSuccessfully)
            return CompleteQReadAsync(pending, destination);
        pending.GetAwaiter().GetResult();
        InterleaveQInPlace(destination.Span);
        return ValueTask.CompletedTask;
    }
    private static async ValueTask CompleteQReadAsync(ValueTask pending, Memory<byte> destination)
    {
        await pending.ConfigureAwait(false);
        InterleaveQInPlace(destination.Span);
    }
    private static void InterleaveQInPlace(Span<byte> destination)
    {
        for (int i = 95; i >= 0; i--)
            destination[i] = (byte)(((destination[i >> 3] >> (7 - (i & 7))) & 1) << 6);
    }
    private static void InterleaveQ(ReadOnlySpan<byte> q, Span<byte> destination)
    {
        for (int i = 0; i < destination.Length; i++) destination[i] = (byte)(((q[i >> 3] >> (7 - (i & 7))) & 1) << 6);
    }
}
