using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Interfaces;
using C = RetroMediaLab.MediaEngine.Constants.MechanicalSoundConstants;

namespace RetroMediaLab.MediaEngine.Services;

/// <summary>Crée les mécaniques de lecteurs d’images et relaie leur activité au propriétaire de la sortie audio.</summary>
public sealed class MediaDriveService : RetroMediaLab.Audio.Contracts.IMechanicalAudioEventSource, RetroMediaLab.Audio.Contracts.IMechanicalAudioNotifications
{
    /// <summary>Signale un lecteur ayant des échantillons à produire, sans ouvrir de sortie audio.</summary>
    public event Action<IMediaDriveMechanics>? AudioAvailable;
    private event Action<RetroMediaLab.Audio.Contracts.IMechanicalAudioSource>? PresentationAudioAvailable;
    event Action<RetroMediaLab.Audio.Contracts.IMechanicalAudioSource>? RetroMediaLab.Audio.Contracts.IMechanicalAudioNotifications.AudioAvailable
    {
        add => PresentationAudioAvailable += value;
        remove => PresentationAudioAvailable -= value;
    }

    private void PublishAudio(IMediaDriveMechanics mechanics)
    {
        AudioAvailable?.Invoke(mechanics);
        PresentationAudioAvailable?.Invoke((RetroMediaLab.Audio.Contracts.IMechanicalAudioSource)mechanics);
    }

    /// <summary>Crée le lecteur de la catégorie reconnue, ou aucun pour un média sans mécanisme disque.</summary>
    public IMediaDriveMechanics? Create(MediaKind kind)
    {
        var device = kind switch { MediaKind.Floppy => C.Floppy, MediaKind.HardDisk => C.HardDisk, MediaKind.Optical => C.Optical, _ => null };
        if (device is null) return null;
        var drive = new MediaDriveMechanics(device);
        drive.AudioAvailable += PublishAudio;
        return drive;
    }

    /// <summary>Associe un lecteur au document reconnu sans recopier le contenu des secteurs.</summary>
    internal MediaImageDocument Attach(MediaImageDocument document)
    {
        if (document.Source.Drive is not null) return document;
        var drive = Create(document.MediaKind);
        if (drive is null) return document;
        drive.Insert();
        return new(document.Source with { Drive = drive }, document.FormatId, document.MediaKind,
            document.Representation, document.FileSystemVolumes, document.Diagnostics, document.Metadata);
    }
}
