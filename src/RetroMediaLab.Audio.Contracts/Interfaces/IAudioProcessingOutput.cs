namespace RetroMediaLab.Emulation.Interfaces;

/// <summary>Traitement de restitution fourni par l'hôte, sans dépendance vers sa présentation.</summary>
public interface IAudioProcessingOutput : IAudioOutput
{
    /// <summary>Le résultat est emprunté jusqu'au prochain appel ; le tampon source reste intact.</summary>
    ReadOnlySpan<short> ProcessSamples(ReadOnlySpan<short> samples, int sampleRate,
        EmulationAudioChannelLayout channelLayout, AudioEqualizerSettings? equalizer);
    /// <summary>Réinitialise l'historique de restitution lors d'une réinitialisation de la machine.</summary>
    void ResetProcessing();
}
