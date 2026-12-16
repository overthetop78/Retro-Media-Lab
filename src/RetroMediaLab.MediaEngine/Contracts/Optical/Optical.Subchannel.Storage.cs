using RetroMediaLab.MediaEngine.Constants;
using IMediaRandomAccessData =
    RetroMediaLab.MediaFileSystems.Interfaces
        .IMediaRandomAccessData;

namespace RetroMediaLab.MediaEngine.Contracts;

public sealed class OpticalSubchannelStorage
{
    public IMediaRandomAccessData Source { get; }

    public long SourceOffset { get; }

    public long SectorCount { get; }

    public int BytesPerSector { get; }

    public int Stride { get; }

    public OpticalSubchannelStorage(
        IMediaRandomAccessData source,
        long sourceOffset,
        long sectorCount,
        int bytesPerSector,
        int stride)
    {
        ArgumentNullException.ThrowIfNull(source);

        ArgumentOutOfRangeException.ThrowIfNegative(
            sourceOffset);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            sectorCount);

        if (bytesPerSector is not (OpticalSectorConstants.Q16SubchannelSize or OpticalSectorConstants.SubchannelSize))
        {
            throw new ArgumentOutOfRangeException(
                nameof(bytesPerSector));
        }

        if (stride < bytesPerSector)
        {
            throw new ArgumentOutOfRangeException(
                nameof(stride));
        }

        long required = checked(
            (sectorCount - 1) * stride +
            bytesPerSector);

        if (sourceOffset > source.Length - required)
        {
            throw new ArgumentException(
                OpticalPregapDiagnostics.SubchannelRangeExceedsSource,
                nameof(sourceOffset));
        }

        Source = source;
        SourceOffset = sourceOffset;
        SectorCount = sectorCount;
        BytesPerSector = bytesPerSector;
        Stride = stride;
    }

    public long GetOffset(long sector)
    {
        if ((ulong)sector >= (ulong)SectorCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sector));
        }

        return checked(SourceOffset + sector * Stride);
    }
}
