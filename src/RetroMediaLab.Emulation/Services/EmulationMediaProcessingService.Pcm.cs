using RetroMediaLab.MediaEngine.Images.Reading.Audio;

namespace RetroMediaLab.Emulation.Services;

internal sealed partial class EmulationMediaProcessingService
{
    public async Task<IEmulationPcmPlayback> OpenPcmPlaybackAsync(string path, CancellationToken cancellationToken = default)
    {
        PcmPlaybackSession session = await PcmPlaybackSession.OpenAsync(path, cancellationToken).ConfigureAwait(false);
        bool transferred = false;
        try
        {
            var playback = new PcmPlayback(session);
            transferred = true;
            return playback;
        }
        finally
        {
            if (!transferred) session.Dispose();
        }
    }

    private sealed class PcmPlayback(PcmPlaybackSession session) : IEmulationPcmPlayback
    {
        public int Channels => session.Channels;
        public int SampleRate => session.SampleRate;
        public long FramePosition => session.FramePosition;
        public long FrameCount => session.FrameCount;
        public int ReadSamples(Span<short> destination, CancellationToken cancellationToken = default)
            => session.ReadSamples(destination, cancellationToken);
        public void SeekFrame(long position) => session.SeekFrame(position);
        public void Dispose() => session.Dispose();
    }
}
