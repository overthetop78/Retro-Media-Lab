using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private static class Yx5200AudioConstants
    {
        internal const int DefaultSampleRate = 48000;
        internal const int AudioBufferLength = 2048;
        internal const int MaximumChannels = 2;
        internal const byte MaximumVolume = 30;
        internal const int AmplifierEnableShift = 8;
        internal const int AmplifierParameterByteMask = 255;
        internal const int AmplifierEnabledValue = 1;
        internal const byte MaximumAmplifierGain = 31;
        internal const int EqualizerPresetCount = (int)Yx5200EqualizerPreset.Bass + 1;
    }
}
