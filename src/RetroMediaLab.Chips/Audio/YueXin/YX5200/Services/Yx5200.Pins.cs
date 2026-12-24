using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{

    public bool DacHighImpedance => !_dacEnabled;

    public bool BusyPinHigh => _playbackState != Yx5200PlaybackState.Playing;
    public bool AmplifierEnabled => _amplifierEnabled;
    public byte AmplifierGain => _amplifierGain;

    private bool SetAmplifier(ushort parameter)
    {
        if ((parameter >> Yx5200AudioConstants.AmplifierEnableShift) > Yx5200AudioConstants.AmplifierEnabledValue || (parameter & Yx5200AudioConstants.AmplifierParameterByteMask) > Yx5200AudioConstants.MaximumAmplifierGain)
        {
            QueueResponse(Yx5200UartConstants.ErrorResponse, (ushort)Yx5200Error.ParameterOutOfRange);
            return false;
        }
        _amplifierEnabled = (parameter >> Yx5200AudioConstants.AmplifierEnableShift) == Yx5200AudioConstants.AmplifierEnabledValue;
        _amplifierGain = (byte)(parameter & Yx5200AudioConstants.MaximumAmplifierGain);
        return true;
    }
}
