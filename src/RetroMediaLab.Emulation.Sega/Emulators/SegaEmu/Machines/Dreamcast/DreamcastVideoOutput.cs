using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D11;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastVideoOutput : IDisposable
{
    private readonly List<byte> _rgb = [];
    private readonly PvrDx11FrameOutput _output = new();
    private DreamcastWindowsVideoSurface? _surface;

    internal double VerticalRefreshRate => _output.VerticalRefreshRate;

    internal void Initialize(PvrFrameBackend backend)
    {
        const int width = 640;
        const int height = 480;
        bool initialized = false;
        try
        {
            if (backend is PvrFrameBackend.Direct3D9 or PvrFrameBackend.OpenGl or PvrFrameBackend.Vulkan)
                _surface = new DreamcastWindowsVideoSurface(width, height, backend == PvrFrameBackend.OpenGl);
            _output.Initialize(width, height, backend, _surface?.Window ?? 0,
                backend == PvrFrameBackend.OpenGl ? _surface!.GetOpenGlProcAddress : null);
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }

    internal VideoFrame? Capture(long sequence, TimeSpan timestamp)
    {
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
