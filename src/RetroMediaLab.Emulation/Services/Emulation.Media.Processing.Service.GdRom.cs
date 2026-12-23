using System.IO;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;

namespace RetroMediaLab.Emulation.Services;

internal sealed partial class EmulationMediaProcessingService
{
    public async Task<IEmulationGdRomDisc> OpenGdRomDiscAsync(string path, CancellationToken cancellationToken = default)
    {
        GdRomDisc session = await GdRomDisc.OpenAsync(path, cancellationToken).ConfigureAwait(false);
        bool transferred = false;
        try
        {
            var disc = new GdRom(session);
            transferred = true;
            return disc;
        }
        finally
        {
            if (!transferred) session.Dispose();
        }
    }

    private sealed class GdRom(GdRomDisc session) : IEmulationGdRomDisc
    {
        public Stream? OpenRootFile(int volumeFrameAddress, string name) => session.OpenRootFile(volumeFrameAddress, name);
        public bool IsGdRom => session.IsGdRom;
        public bool IsXa => session.IsXa;
        public IReadOnlyList<IEmulationOpticalTrack> Tracks { get; } = session.Tracks.Select(track => (IEmulationOpticalTrack)new OpticalTrack(track)).ToArray();
        public Task PrecacheAsync(CancellationToken cancellationToken = default) => session.PrecacheAsync(cancellationToken);
        public ValueTask ReadDataSectorAsync(int frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default)
            => session.ReadDataSectorAsync(frameAddress, destination, cancellationToken);
        public ValueTask ReadAudioSectorAsync(int frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default)
            => session.ReadAudioSectorAsync(frameAddress, destination, cancellationToken);
        public ValueTask ReadRawSectorAsync(int frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default)
            => session.ReadRawSectorAsync(frameAddress, destination, cancellationToken);
        public ValueTask<byte[]?> ReadSubchannelAsync(int frameAddress, CancellationToken cancellationToken = default)
            => session.ReadSubchannelAsync(frameAddress, cancellationToken);
        public Task<(byte[] Bootstrap, string ExecutableName, byte[] Executable)> ReadBootImageAsync(int maximumExecutableBytes, CancellationToken cancellationToken = default)
            => session.ReadBootImageAsync(maximumExecutableBytes, cancellationToken);
        public void Dispose() => session.Dispose();
    }
}
