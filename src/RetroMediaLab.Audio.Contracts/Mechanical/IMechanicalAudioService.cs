using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Interfaces;

namespace RetroMediaLab.Audio.Contracts;

/// <summary>Restitution empruntée par les producteurs, fournie explicitement par l'hôte.</summary>
public interface IMechanicalAudioService
{
    IMechanicalAudioRenderer CreateRenderer(string device);
    IReadOnlyList<string> Profiles(string device);
    string ProfileDisplayName(string profile);
    short[] Render(string device, string operation, int sampleRate, int sampleCount, long offset,
        string? profile = null, double volumePercent = 50);
    double Duration(string device, string? profile, string operation);
    short[] ProtectMix(IReadOnlyList<double> samples);
}

/// <summary>État sonore d'un lecteur ; aucune commande de lecteur n'est accessible au rendu.</summary>
public interface IMechanicalAudioRenderer
{
    bool HasPendingAudio { get; }
    void Configure(string? profile, double volumePercent, bool soundEnabled, bool motorRunning);
    void SetMotor(bool running);
    void SetTapeOperation(string operation);
    void Enqueue(string operation, int distance = 1, int direction = 1, int cylinder = -1);
    short[] RenderAudio(int sampleRate, int sampleCount, MediaDriveState state);
    void Reset();
}

/// <summary>Notifications historiques des propriétaires de lecteurs, conservées pour compatibilité.</summary>
/// <remarks>Les consommateurs de restitution utilisent IMechanicalAudioNotifications, qui ne transmet aucune commande.</remarks>
public interface IMechanicalAudioEventSource
{
    event Action<IMediaDriveMechanics>? AudioAvailable;
}
