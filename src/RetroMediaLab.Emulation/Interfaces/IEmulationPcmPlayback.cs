namespace RetroMediaLab.Emulation.Interfaces;

/// <summary>Session PCM possédée et libérée par son appelant.</summary>
public interface IEmulationPcmPlayback : IDisposable
{
    int Channels { get; }
    int SampleRate { get; }
    long FramePosition { get; }
    long FrameCount { get; }
    int ReadSamples(Span<short> destination, CancellationToken cancellationToken = default);
    void SeekFrame(long position);
}
