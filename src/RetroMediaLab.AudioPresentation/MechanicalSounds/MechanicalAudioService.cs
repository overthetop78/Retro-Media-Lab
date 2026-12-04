using RetroMediaLab.Audio.Contracts;
using RetroMediaLab.AudioPresentation.MechanicalSounds.Functions;
using ProfilesCatalog = RetroMediaLab.AudioPresentation.MechanicalSounds.Dictionaries.MechanicalSoundProfiles;

namespace RetroMediaLab.AudioPresentation.MechanicalSounds;

/// <summary>Banque et calculs partagés, utilisables sans charger de moteur média ou d'émulation.</summary>
public sealed class MechanicalAudioService : IMechanicalAudioService
{
    public IMechanicalAudioRenderer CreateRenderer(string device)
    {
        if (RecordedMechanicalSoundFunctions.BaseProfile(device) is null) throw new ArgumentOutOfRangeException(nameof(device));
        return new MechanicalAudioRenderer(device);
    }
    public IReadOnlyList<string> Profiles(string device) => MechanicalSoundFunctions.Profiles(device);
    public string ProfileDisplayName(string profile) => ProfilesCatalog.DisplayName(profile);
    public short[] Render(string device, string operation, int sampleRate, int sampleCount, long offset, string? profile = null, double volumePercent = 50)
        => MechanicalSoundFunctions.Render(device, operation, sampleRate, sampleCount, offset, profile, volumePercent);
    public double Duration(string device, string? profile, string operation) => MechanicalSoundFunctions.Duration(device, profile, operation);
    public short[] ProtectMix(IReadOnlyList<double> samples) => MechanicalSoundFunctions.ProtectMix(samples);
}
