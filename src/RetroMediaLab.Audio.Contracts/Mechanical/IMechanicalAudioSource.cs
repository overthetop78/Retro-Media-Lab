using RetroMediaLab.MediaEngine.Contracts;

namespace RetroMediaLab.Audio.Contracts;

/// <summary>Consultation et restitution empruntées, sans commande matérielle.</summary>
public interface IMechanicalAudioSource
{
    MediaDriveState State { get; }
    bool HasPendingAudio { get; }
    short[] RenderAudio(int sampleRate, int sampleCount);
}

/// <summary>Seul contrat de notification reçu par un consommateur de restitution.</summary>
public interface IMechanicalAudioNotifications
{
    event Action<IMechanicalAudioSource>? AudioAvailable;
}
