using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.Audio.Contracts;

/// <summary>Réglages propres à une restitution, indépendants du module et de ses options natives.</summary>
public sealed record AudioPresentationSettings(AudioEqualizerSettings? Equalizer = null)
{
    /// <summary>Compatibility default; an explicit owner profile disables the module EQ fallback.</summary>
    public bool UseModuleEqualizer { get; init; } = true;
}

/// <summary>Configuration de l'hôte ; le module ne possède ni ces réglages ni leurs filtres.</summary>
public interface IAudioPresentationOutput : IAudioProcessingOutput
{
    bool HasActiveEqualizer { get; }
    void Configure(AudioPresentationSettings settings);
}
