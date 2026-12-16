using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Contracts;

public readonly record struct OpticalSubchannelProvenance(
    OpticalSubchannelChannels Recorded,
    OpticalSubchannelChannels Reconstructed)
{
    public OpticalSubchannelChannels Available =>
        Recorded | Reconstructed;

    public OpticalSubchannelChannels Unavailable =>
        OpticalSubchannelChannels.All & ~Available;
}
