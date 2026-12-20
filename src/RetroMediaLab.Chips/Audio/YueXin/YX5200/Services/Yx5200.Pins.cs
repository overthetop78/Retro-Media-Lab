using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private bool _amplifierEnabled;
    private byte _amplifierGain;

    public bool BusyPinHigh => _playbackState != Yx5200PlaybackState.Playing;
    public bool AmplifierEnabled => _amplifierEnabled;
    public byte AmplifierGain => _amplifierGain;

    private bool SetAmplifier(ushort parameter)
    {
        if ((parameter >> 8) > 1 || (parameter & 255) > 31)
        {
            QueueResponse(0x40, 5);
            return false;
        }
        _amplifierEnabled = (parameter >> 8) == 1;
        _amplifierGain = (byte)(parameter & 31);
        return true;
    }
}
