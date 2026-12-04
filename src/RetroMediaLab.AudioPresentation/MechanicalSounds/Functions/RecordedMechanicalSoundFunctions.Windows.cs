using System.IO;
using NAudio.Wave;

namespace RetroMediaLab.AudioPresentation.MechanicalSounds.Functions;

internal sealed partial class RecordedMechanicalSoundFunctions
{
    private static WaveStream OpenFlac(Stream stream) => new StreamMediaFoundationReader(stream,
        new MediaFoundationReader.MediaFoundationReaderSettings { RequestFloatOutput = true });
}
