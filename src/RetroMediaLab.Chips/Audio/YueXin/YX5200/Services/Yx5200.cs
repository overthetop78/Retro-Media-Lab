using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200 : IYx5200
{
    public int ContextSize => checked(Yx5200ContextConstants.Size + _txBytes.Count);
    private readonly CancellationToken _cancellation;
    private int _sampleRate;
    private readonly bool _requireChecksum;

    public Yx5200(BandLimitedBuffer output, IYx5200MediaProvider media, CancellationToken cancellation, bool requireChecksum = true, bool transmitConnected = true, int transmitBufferLimit = 4096)
    {
        _output = output;
        _media = media;
        _cancellation = cancellation;
        _requireChecksum = requireChecksum;
        ArgumentOutOfRangeException.ThrowIfLessThan(transmitBufferLimit, Yx5200UartConstants.FrameLength);
        _transmitConnected = transmitConnected;
        _transmitBufferLimit = transmitBufferLimit;
    }

    public void Initialize(int sampleRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        _sampleRate = sampleRate;
        _output.SetRates(_track?.SampleRate ?? Yx5200AudioConstants.DefaultSampleRate, _sampleRate);
    }
}
