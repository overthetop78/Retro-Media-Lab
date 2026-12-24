using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{

    public Yx5200EqualizerPreset EqualizerPreset => _equalizerPreset;
    public bool EqualizerAudioApplied => _track is not null && _equalizerAudioApplied;

    private bool SetEqualizer(ushort parameter)
    {
        if (parameter > (ushort)Yx5200EqualizerPreset.Bass)
        {
            QueueResponse(Yx5200UartConstants.ErrorResponse, (ushort)Yx5200Error.ParameterOutOfRange);
            return false;
        }
        _equalizerPreset = (Yx5200EqualizerPreset)parameter;
        _equalizerAudioApplied = _track?.TrySetEqualizer(_equalizerPreset) ?? false;
        _backgroundTrack?.TrySetEqualizer(_equalizerPreset);
        return true;
    }
}
