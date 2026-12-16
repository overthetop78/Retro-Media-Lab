using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public sealed partial class OpticalDiscSession
{
    public OpticalSubchannelProvenance
        GetFrameSubchannelProvenance(
            int trackIndex,
            long relativeSector)
    {
        ObjectDisposedException.ThrowIf(
            _disposed, this);

        OpticalTrackDescriptor track =
            _tracks[trackIndex];

        if (relativeSector < -track.StoredPregapSectors ||
            relativeSector >= track.SectorCount ||
            !track.HasSubchannels)
        {
            return new(
                OpticalSubchannelChannels.None,
                OpticalSubchannelChannels.Pq);
        }

        return track.SubchannelBytesPerSector switch
        {
            OpticalSectorConstants.SubchannelSize =>
                new(
                    OpticalSubchannelChannels.All,
                    OpticalSubchannelChannels.None),

            16 =>
                new(
                    OpticalSubchannelChannels.Q,
                    OpticalSubchannelChannels.None),

            _ => throw new NotSupportedException()
        };
    }
}
