using System.Globalization;
using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.GenesisPlusGXCS.Factories;

internal sealed partial class MachineFactory
{
    public override AudioEqualizerSettings? GetAudioEqualizerSettings(MachineConfiguration configuration,
        IReadOnlyDictionary<string, string> options)
    {
        if (Option("audio_filter") != "EQ") return null;
        return new(Gain("audio_eq_low"), Gain("audio_eq_mid"), Gain("audio_eq_high"),
            MixStereoToMono: Option("sound_output") == "mono");

        string Option(string suffix)
        {
            string key = "genesis_plus_gx_" + suffix;
            return options.GetValueOrDefault(key)
                ?? CoreDefinition.Options.FirstOrDefault(option => option.Key == key)?.DefaultValue ?? "";
        }
        int Gain(string suffix) => int.TryParse(Option(suffix).TrimEnd('%'), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out int gain) ? gain : 100;
    }
}
