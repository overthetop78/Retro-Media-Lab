using System.Globalization;
using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.Emulation.Sega.Common.Services;

internal sealed partial class Machine
{
    /// <summary>Relie les options persistantes existantes au traitement de sortie commun.</summary>
    private void ConfigureAudioEqualizer()
    {
        // Only SegaEmu's SoundUnit previously applied this equalizer. Other cores keep their output.
        bool enabled = Configuration.Model is not (ModelConstants.Dreamcast or ModelConstants.Saturn)
            && _core.Options.Any(option => option.Key == "segaemu_audio_filter")
            && _currentOptions.GetValueOrDefault("segaemu_audio_filter") == "EQ";
        _audio.SetEqualizer(enabled ? new AudioEqualizerSettings(
            Gain("segaemu_audio_eq_low"), Gain("segaemu_audio_eq_mid"), Gain("segaemu_audio_eq_high"),
            MixStereoToMono: Configuration.Model == ModelConstants.Sg1000
                || _currentOptions.GetValueOrDefault("segaemu_sound_output") == "mono") : null);

        int Gain(string key) => _currentOptions.TryGetValue(key, out string? value)
            && int.TryParse(value.TrimEnd('%'), NumberStyles.Integer, CultureInfo.InvariantCulture, out int gain)
                ? gain : 100;
    }
}
