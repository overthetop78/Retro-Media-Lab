using System.Globalization;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories;

internal sealed partial class MachineFactory
{
    /// <summary>Conserve les anciennes options SegaEmu comme données de configuration, sans sortie physique.</summary>
    public override AudioEqualizerSettings? GetAudioEqualizerSettings(MachineConfiguration configuration,
        IReadOnlyDictionary<string, string> options)
    {
        if (configuration.Model is ModelConstants.Dreamcast or ModelConstants.Saturn
            || Option("audio_filter") != "EQ") return null;

        return new AudioEqualizerSettings(Gain("audio_eq_low"), Gain("audio_eq_mid"), Gain("audio_eq_high"),
            MixStereoToMono: configuration.Model == ModelConstants.Sg1000 || Option("sound_output") == "mono");

        string Option(string suffix)
        {
            string key = CoreConstants.Id + "_" + suffix;
            return options.GetValueOrDefault(key)
                ?? CoreDefinition.Options.FirstOrDefault(option => option.Key == key)?.DefaultValue ?? "";
        }

        int Gain(string suffix) => int.TryParse(Option(suffix).TrimEnd('%'), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out int gain) ? gain : 100;
    }
}
