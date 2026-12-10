using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaFileSystems.Interfaces;

namespace RetroMediaLab.MediaEngine.Contracts;

public sealed partial class OpticalTrackDescriptor
{
    // Filesystem blocks are distinct from the physical Mode 2 sector window.
    private bool HasXaFileSystemBlocks => Mode is OpticalTrackMode.Mode2Data2336 or OpticalTrackMode.Mode2Raw2352 or OpticalTrackMode.Mode2FormMixData2336;
    int IMediaOpticalTrack.UserDataLength => HasXaFileSystemBlocks ? 2048 : UserDataLength;

    async ValueTask<byte[]> IMediaOpticalTrack.ReadUserDataAsync(long relativeSector, CancellationToken cancellationToken)
    {
        if (!HasXaFileSystemBlocks)
            return await ReadUserDataAsync(relativeSector, cancellationToken).ConfigureAwait(false);
        var data = new byte[2048];
        await SectorReader.ReadUserDataAsync(this, relativeSector, data, cancellationToken).ConfigureAwait(false);
        return data;
    }
}
