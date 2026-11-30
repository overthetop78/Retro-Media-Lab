using RetroMediaLab.Emulation.Interfaces;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastVideoOutput : IDisposable
{
    private readonly List<byte> _rgb = [];
    private readonly PvrFrameOutput _output = new();
    private DreamcastWindowsVideoSurface? _surface;
    private bool _directXrgb;

    internal double VerticalRefreshRate => _output.VerticalRefreshRate;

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
            _directXrgb = backend is PvrFrameBackend.Direct3D11 or PvrFrameBackend.Direct3D11Oit
                or PvrFrameBackend.Vulkan or PvrFrameBackend.VulkanOit;
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }

    internal bool TryPresentD3D11(long sequence, TimeSpan timestamp, Func<D3D11VideoFrame, bool> presenter) =>
        _output.TryPresentSharedD3D11Frame((handle, width, height) => presenter(new(handle, width, height, sequence, timestamp)));

    internal bool TryPresentVulkan(long sequence, TimeSpan timestamp, Func<VulkanVideoFrame, bool> presenter) =>
        _output.TryPresentSharedVulkanFrame(frame => presenter(new(frame.Memory, frame.Ready, frame.Released,
            frame.AllocationSize, frame.MemoryTypeIndex, frame.AllocationId, frame.PhysicalDeviceId, frame.DriverId,
            frame.Width, frame.Height, sequence, timestamp)));

    internal bool TryPresentOpenGl(long sequence, TimeSpan timestamp, Func<OpenGlVideoFrame, bool> presenter)
    {
        if (_surface is not { OpenGlContext: not 0 } surface)
            return false;

        return _output.TryPresentSharedOpenGlFrame((texture, fence, width, height) =>
            presenter(new(surface.OpenGlContext, surface.OpenGlPixelFormat, texture, fence, width, height, sequence, timestamp)));
    }

    internal VideoFrame? Capture(long sequence, TimeSpan timestamp)
    {
        if (_directXrgb)
        {
            byte[]? frame = _output.ReadVideoFrame(out int frameWidth, out int frameHeight);
            return frame is null ? null : new VideoFrame(frame, frameWidth, frameHeight, checked(frameWidth * sizeof(uint)),
                EmulationPixelFormat.Xrgb8888, (float)frameWidth / frameHeight, sequence, timestamp);
        }

        _rgb.Clear();
        if (!_output.TryCopyLastFrame(_rgb, out int width, out int height))
            return null;

        int pitch = checked(width * sizeof(uint));
        byte[] pixels = GC.AllocateUninitializedArray<byte>(checked(height * pitch));
        Span<byte> source = CollectionsMarshal.AsSpan(_rgb);
        for (int src = 0, dst = 0; dst < pixels.Length; src += 3, dst += 4)
        {
            pixels[dst] = source[src + 2];
            pixels[dst + 1] = source[src + 1];
            pixels[dst + 2] = source[src];
            pixels[dst + 3] = 255;
        }
        return new VideoFrame(pixels, width, height, pitch, EmulationPixelFormat.Xrgb8888, (float)width / height, sequence, timestamp);
    }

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
