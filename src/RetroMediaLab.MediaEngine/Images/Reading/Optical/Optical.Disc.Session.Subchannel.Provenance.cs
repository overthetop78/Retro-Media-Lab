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
        ObjectDisposedException.ThrowIf(_disposed, this);

        OpticalTrackDescriptor track =
            _tracks[trackIndex];

        if (!track.HasStoredSubchannel(relativeSector))
        {
            return new(
                OpticalSubchannelChannels.None,
                OpticalSubchannelChannels.Pq);
        }

        return track.GetStoredSubchannelWidth(
            relativeSector) switch
        {
            OpticalSectorConstants.SubchannelSize =>
                new(
                    OpticalSubchannelChannels.All,
                    OpticalSubchannelChannels.None),

            OpticalSectorConstants.Q16SubchannelSize => new(
                OpticalSubchannelChannels.Q,
                OpticalSubchannelChannels.None),

            _ => throw new NotSupportedException()
        };
    }
}
