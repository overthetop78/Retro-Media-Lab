using System.IO;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;

internal sealed class MediaPcmPlayback : IYx5200AudioPlayback
{
    private readonly IEmulationPcmPlayback _session;
    private readonly CancellationToken _cancellation;
    public int Channels => _session.Channels;
    public int SampleRate => _session.SampleRate;
    public ulong SamplePosition => (ulong)_session.FramePosition;
    public bool HasError { get; private set; }
    private MediaPcmPlayback(IEmulationPcmPlayback session, CancellationToken cancellation) { _session = session; _cancellation = cancellation; }
    public static async Task<MediaPcmPlayback> OpenAsync(string path, CancellationToken cancellation)
    {
        IEmulationPcmPlayback session = await EmulationSdk.MediaProcessing.OpenPcmPlaybackAsync(path,cancellation).ConfigureAwait(false);
        bool transferred = false;
        try { MediaPcmPlayback playback = new(session,cancellation); transferred = true; return playback; }
        finally { if (!transferred) session.Dispose(); }
    }
    public int ReadSamples(Span<short> destination)
    {
        try { return _session.ReadSamples(destination,_cancellation); }
        catch (IOException) { HasError = true; return 0; }
    }
    public void SeekSample(ulong position) => _session.SeekFrame(checked((long)position));
    public void Dispose() => _session.Dispose();
}
