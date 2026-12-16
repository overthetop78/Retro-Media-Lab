using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Contracts;

/// <summary>Contains one validated CHD optical track declaration decoded from CHTR or CHT2 metadata.</summary>
internal sealed class ChdOpticalTrackMetadata
{
    public ChdOpticalTrackMetadata(int trackNumber, OpticalTrackMode mode, int dataSize, int subchannelSize, long frameCount, long pregapFrames, long postgapFrames, bool pregapStored)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(trackNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dataSize);
        ArgumentOutOfRangeException.ThrowIfNegative(subchannelSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(frameCount);
        ArgumentOutOfRangeException.ThrowIfNegative(pregapFrames);
        ArgumentOutOfRangeException.ThrowIfNegative(postgapFrames);
        if (pregapStored && pregapFrames >= frameCount)
            throw new ArgumentException("The CHD pregap must be shorter than the track.", nameof(pregapFrames));

        TrackNumber = trackNumber;
        Mode = mode;
        DataSize = dataSize;
        SubchannelSize = subchannelSize;
        FrameCount = frameCount;
        PregapFrames = pregapFrames;
        PostgapFrames = postgapFrames;
        PregapStored = pregapStored;
    }

    public int TrackNumber { get; }
    public OpticalTrackMode Mode { get; }
    public int DataSize { get; }
    public int SubchannelSize { get; }
    public long FrameCount { get; }
    public long PregapFrames { get; }
    public long PostgapFrames { get; }
    public bool PregapStored { get; }
    public long PaddingFrames { get; init; }
    public bool IsGdRom { get; init; }
    public bool UsesLittleEndianAudio { get; init; }
    public OpticalTrackMode PregapMode { get; init; }

    public int PregapDataSize { get; init; }

    public int PregapSubchannelSize { get; init; }

    public bool SubchannelsSeparated { get; init; }

    public bool PregapSubchannelsSeparated { get; init; }
}
