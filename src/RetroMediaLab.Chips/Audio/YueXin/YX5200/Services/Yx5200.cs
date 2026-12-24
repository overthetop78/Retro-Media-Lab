using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200 : IYx5200
{

    public Yx5200(BandLimitedBuffer output, IYx5200MediaProvider media, CancellationToken cancellation, bool requireChecksum = true, bool transmitConnected = true, int transmitBufferLimit = Yx5200UartConstants.DefaultTransmitBufferLimit)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(media);
        _output = output;
        _media = media;
        _cancellation = cancellation;
        _requireChecksum = requireChecksum;
        ArgumentOutOfRangeException.ThrowIfLessThan(transmitBufferLimit, Yx5200UartConstants.FrameLength);
        _transmitConnected = transmitConnected;
        _transmitBufferLimit = transmitBufferLimit;
    }


}
