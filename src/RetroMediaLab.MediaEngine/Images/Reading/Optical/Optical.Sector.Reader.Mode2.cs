using System.Buffers;
using System.IO;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public sealed partial class OpticalSectorReader
{
    // Explicit XA reads leave the existing 2336-byte, potentially formless window intact.
    internal static bool IsXaDataRequest(OpticalTrackMode mode, int length) =>
        mode is OpticalTrackMode.Mode2Data2336 or OpticalTrackMode.Mode2FormMixData2336
            or OpticalTrackMode.Mode2Raw2352
        && length is OpticalSectorConstants.Mode2Form1DataSize or OpticalSectorConstants.Mode2Form2DataSize;

    private async ValueTask ReadXaUserDataAsync(OpticalTrackDescriptor track, long relativeSector,
        Memory<byte> destination, CancellationToken cancellationToken)
    {
        using var buffer = MemoryPool<byte>.Shared.Rent(track.StoredSectorSize);
        var sector = buffer.Memory[..track.StoredSectorSize];
        await ReadStoredSectorAsync(track, relativeSector, sector, cancellationToken).ConfigureAwait(false);
        CopyXaUserData(track.Mode, sector.Span, destination.Span);
    }

    internal static void CopyXaUserData(OpticalTrackMode mode, ReadOnlySpan<byte> sector, Span<byte> destination)
    {
        int offset = mode == OpticalTrackMode.Mode2Raw2352 ? OpticalSectorConstants.Mode2RawUserDataOffset : 0;
        if (sector.Length < offset + OpticalSectorConstants.Mode2Data2336Size)
            throw new InvalidDataException("The stored Mode 2 sector is incomplete.");
        var subheader = sector.Slice(offset, OpticalSectorConstants.XaSubheaderSize);
        if (!subheader[..4].SequenceEqual(subheader[4..]))
            throw new InvalidDataException("The Mode 2 sector does not contain a consistent XA subheader.");
        int length = (subheader[2] & OpticalSectorConstants.XaForm2Mask) == 0
            ? OpticalSectorConstants.Mode2Form1DataSize : OpticalSectorConstants.Mode2Form2DataSize;
        if (destination.Length != length)
            throw new InvalidDataException("The requested user-data size does not match this XA sector's form.");
        sector.Slice(offset + OpticalSectorConstants.XaSubheaderSize, length).CopyTo(destination);
    }
}
