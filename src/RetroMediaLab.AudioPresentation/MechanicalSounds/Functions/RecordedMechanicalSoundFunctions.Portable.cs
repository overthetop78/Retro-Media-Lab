using System.IO;
using NAudio.Wave;

namespace RetroMediaLab.AudioPresentation.MechanicalSounds.Functions;

internal sealed partial class RecordedMechanicalSoundFunctions
{
    private static WaveStream OpenFlac(Stream stream) => throw new PlatformNotSupportedException(
        "The existing mechanical FLAC bank requires the Windows Media Foundation decoder.");
}
