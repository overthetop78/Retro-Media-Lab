using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public readonly record struct
    EmulationOpticalSubchannelProvenance(
        EmulationOpticalSubchannelChannels Recorded,
        EmulationOpticalSubchannelChannels Reconstructed)
{
    public EmulationOpticalSubchannelChannels Available =>
        Recorded | Reconstructed;

    public EmulationOpticalSubchannelChannels Unavailable =>
        EmulationOpticalSubchannelChannels.All & ~Available;
}
