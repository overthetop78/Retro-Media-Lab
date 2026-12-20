using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private Yx5200EqualizerPreset _equalizerPreset;
    private bool _equalizerAudioApplied;

    public Yx5200EqualizerPreset EqualizerPreset => _equalizerPreset;
    public bool EqualizerAudioApplied => _track is not null && _equalizerAudioApplied;

    private bool SetEqualizer(ushort parameter)
    {
        if (parameter > (ushort)Yx5200EqualizerPreset.Bass)
        {
            QueueResponse(0x40, 5);
            return false;
        }
        _equalizerPreset = (Yx5200EqualizerPreset)parameter;
        _equalizerAudioApplied = _track?.TrySetEqualizer(_equalizerPreset) ?? false;
        _backgroundTrack?.TrySetEqualizer(_equalizerPreset);
        return true;
    }
}
