using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastVideoOutput : IDisposable
{
    private readonly PvrFrameOutput _output;
    private DreamcastWindowsVideoSurface? _surface;
    private byte[] _borrowedPixels = [];
    private readonly Func<int, byte[]> _getBorrowedPixels;

    internal DreamcastVideoOutput(HollyChip holly)
    {
        _output = holly.CreateFrameOutput();
        _getBorrowedPixels = GetBorrowedPixels;
    }

    private byte[] GetBorrowedPixels(int byteCount)
    {
        if (_borrowedPixels.Length < byteCount)
            _borrowedPixels = GC.AllocateUninitializedArray<byte>(byteCount);
        return _borrowedPixels;
    }

    internal double VerticalRefreshRate => _output.VerticalRefreshRate;

    internal void PrepareVulkanSharedPresentation(bool available) =>
        _output.PrepareSharedVulkanPresentation(available);

    internal void Initialize(PvrFrameBackend backend)
    {
        const int width = 640;
        const int height = 480;
        bool initialized = false;
        try
        {
            bool openGl = backend is PvrFrameBackend.OpenGl or PvrFrameBackend.OpenGlOit;
            if (openGl || backend is PvrFrameBackend.Vulkan or PvrFrameBackend.VulkanOit)
                _surface = new DreamcastWindowsVideoSurface(width, height, openGl);
            _output.Initialize(width, height, backend, _surface?.Window ?? 0,
                openGl ? _surface!.GetOpenGlProcAddress : null);
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }

    internal bool TryPresentD3D11(long sequence, TimeSpan timestamp, Func<D3D11VideoFrame, bool> presenter,
        bool keyedTransfer = false)
    {
        if (!keyedTransfer)
            return _output.TryPresentSharedD3D11Frame((handle, width, height) => presenter(new(handle, width, height, sequence, timestamp)));
        return _output.TryPresentSharedD3D11Frame(offer => presenter(new(offer.SharedHandle, offer.Width,
            offer.Height, sequence, timestamp)
        {
            AcquireKey = offer.AcquireKey, Slot = offer.Slot, Generation = offer.Generation, Acquired = offer.Acquired
        }));
    }

    internal bool TryPresentVulkan(long sequence, TimeSpan timestamp, Func<VulkanVideoFrame, bool> presenter) =>
        _output.TryPresentSharedVulkanFrame(frame => presenter(new(frame.Memory, frame.Ready, frame.Released,
            frame.AllocationSize, frame.MemoryTypeIndex, frame.AllocationId, frame.PhysicalDeviceId, frame.DriverId,
            frame.Width, frame.Height, sequence, timestamp)
            { Slot = frame.Slot, Generation = frame.Generation, Consumed = frame.Consumed }));

    internal bool TryPresentOpenGl(long sequence, TimeSpan timestamp, Func<OpenGlVideoFrame, bool> presenter)
    {
        if (_surface is not { OpenGlContext: not 0 } surface)
            return false;

        return _output.TryPresentSharedOpenGlFrame(offer =>
            presenter(new(surface.OpenGlContext, surface.OpenGlPixelFormat, offer.Texture, offer.Fence,
                offer.Width, offer.Height, sequence, timestamp)
            {
                Slot = offer.Slot, Generation = offer.Generation, ReturnFence = offer.ReturnFence
            }));
    }

    internal VideoFrame? Capture(long sequence, TimeSpan timestamp)
    {
        byte[]? pixels = _output.ReadVideoFrame(out int width, out int height);
        return pixels is null ? null : new VideoFrame(pixels, width, height, checked(width * sizeof(uint)),
            EmulationPixelFormat.Xrgb8888, (float)width / height, sequence, timestamp);
    }

    internal bool TryPresentBorrowed(long sequence, TimeSpan timestamp, BorrowedVideoFramePresenter present,
        out VideoFrame? fallback, bool allowDeferred = false)
    {
        fallback = null;
        byte[]? pixels = null;
        int width = 0, height = 0;
        long completedSequence = sequence;
        TimeSpan completedTimestamp = timestamp;
        var status = allowDeferred
            ? _output.ReadQueuedVideoFrame(sequence, timestamp, out pixels,
                out width, out height, out completedSequence, out completedTimestamp, _getBorrowedPixels)
            : PvrFrameReadbackStatus.Unsupported;
        if (status != PvrFrameReadbackStatus.Unsupported
            && ((status & PvrFrameReadbackStatus.RequestAccepted) != 0 || pixels is not null))
        {
            if (pixels is null) return true;
        }
        else
        {
            _output.InvalidateFrameReadbacks();
            completedSequence = sequence;
            completedTimestamp = timestamp;
            pixels = _output.ReadVideoFrame(out width, out height, _getBorrowedPixels);
        }
        if (pixels is null)
            return false;
        int pitch = checked(width * sizeof(uint));
        ReadOnlySpan<byte> image = pixels.AsSpan(0, checked(pitch * height));
        if (present(image, width, height, pitch, completedSequence, completedTimestamp))
            return true;
        fallback = new VideoFrame(image.ToArray(), width, height, pitch,
            EmulationPixelFormat.Xrgb8888, (float)width / height, completedSequence, completedTimestamp);
        return false;
    }

    internal void InvalidateFrameReadbacks() => _output.InvalidateFrameReadbacks();

    public void Dispose()
    {
        try
        {
            _output.Dispose();
        }
        finally
        {
            _surface?.Dispose();
            _surface = null;
        }
    }
}
