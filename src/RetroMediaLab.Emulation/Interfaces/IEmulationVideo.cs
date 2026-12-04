namespace RetroMediaLab.Emulation.Interfaces;

/// <summary>Les pixels sont empruntés uniquement jusqu’au retour du rappel synchrone.</summary>
public delegate bool BorrowedVideoFramePresenter(ReadOnlySpan<byte> pixels, int width, int height,
    int pitch, long sequence, TimeSpan timestamp);

public interface IEmulationVideo
{
    VideoFrame? LatestFrame { get; }
    double FramesPerSecond { get; }
    bool TrySetD3D11FramePresenter(Func<D3D11VideoFrame, bool>? presenter, Func<bool>? available = null) => false;
    bool TrySetD3D11FramePresenter(Func<D3D11VideoFrame, bool>? presenter, Func<bool>? available,
        bool keyedTransfer) => TrySetD3D11FramePresenter(presenter, available);
    bool TrySetOpenGlFramePresenter(Func<OpenGlVideoFrame, bool>? presenter, Func<bool>? available = null) => false;
    // Accept only after queuing the ready wait and the ownership return that signals Released.
    bool TrySetVulkanFramePresenter(Func<VulkanVideoFrame, bool>? presenter, Func<bool>? available = null) => false;
    // fallback is the caller-owned FrameReady subscription; any other subscriber requires owned pixels.
    bool TrySetBorrowedFramePresenter(BorrowedVideoFramePresenter? presenter,
        EventHandler<VideoFrame>? fallback = null) => false;
    // Permission to defer is opt-in; implementations without that capability keep their synchronous path.
    bool TrySetBorrowedFramePresenter(BorrowedVideoFramePresenter? presenter,
        EventHandler<VideoFrame>? fallback, Func<bool>? allowDeferred) =>
        TrySetBorrowedFramePresenter(presenter, fallback);
    event EventHandler<VideoFrame>? FrameReady;
    IReadOnlyList<EmulationPeripheralScreen> PeripheralScreens => [];
    event EventHandler? PeripheralScreensChanged { add { } remove { } }
}

public readonly record struct D3D11VideoFrame(nint SharedHandle, int Width, int Height, long Sequence, TimeSpan Timestamp)
{
    public ulong AcquireKey { get; init; }
    public int Slot { get; init; }
    public long Generation { get; init; }
    public Action? Acquired { get; init; }
}

public readonly record struct OpenGlVideoFrame(nint Context, int PixelFormat, uint Texture, nint Fence,
    int Width, int Height, long Sequence, TimeSpan Timestamp)
{
    public int Slot { get; init; }
    public long Generation { get; init; }
    // True transfers ownership to the producer; otherwise the consumer retains it.
    public Func<nint, bool>? ReturnFence { get; init; }
}

public readonly record struct VulkanVideoFrame(nint Memory, nint Ready, nint Released, ulong AllocationSize,
    uint MemoryTypeIndex, Guid AllocationId, Guid PhysicalDeviceId, Guid DriverId, int Width, int Height, long Sequence, TimeSpan Timestamp)
{
    public int Slot { get; init; }
    public long Generation { get; init; }
    // Invoke after submitting the copy that waits on Ready and signals Released,
    // even if the subsequent presentation fails. Never retain this callback.
    public Action? Consumed { get; init; }
}
