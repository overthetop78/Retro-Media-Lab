using System.IO;

namespace RetroMediaLab.Emulation.Interfaces;

/// <summary>Session GD-ROM adressée en trames, possédée par son appelant.</summary>
public interface IEmulationGdRomDisc : IDisposable
{
    const int FirstFrameAddress = 150;
    const int DataSectorSize = 2048;
    const int AudioSectorSize = 2352;
    /// <summary>Opens a root file; disposing the returned stream leaves this session open.</summary>
    Stream? OpenRootFile(int volumeFrameAddress, string name);
    bool IsGdRom { get; }
    bool IsXa { get; }
    IReadOnlyList<IEmulationOpticalTrack> Tracks { get; }
    Task PrecacheAsync(CancellationToken cancellationToken = default);
    ValueTask ReadDataSectorAsync(int frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default);
    ValueTask ReadAudioSectorAsync(int frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default);
    ValueTask ReadRawSectorAsync(int frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default);
    ValueTask<byte[]?> ReadSubchannelAsync(int frameAddress, CancellationToken cancellationToken = default);
    Task<(byte[] Bootstrap, string ExecutableName, byte[] Executable)> ReadBootImageAsync(int maximumExecutableBytes, CancellationToken cancellationToken = default);
}
