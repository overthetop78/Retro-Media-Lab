namespace RetroMediaLab.Emulation.Interfaces;

public interface IEmulationVideo
{
    VideoFrame? LatestFrame { get; }
    double FramesPerSecond { get; }
    bool TrySetD3D11FramePresenter(Func<D3D11VideoFrame, bool>? presenter, Func<bool>? available = null) => false;
    event EventHandler<VideoFrame>? FrameReady;
    IReadOnlyList<EmulationPeripheralScreen> PeripheralScreens => [];
}

public readonly record struct D3D11VideoFrame(nint SharedHandle, int Width, int Height, long Sequence, TimeSpan Timestamp);
