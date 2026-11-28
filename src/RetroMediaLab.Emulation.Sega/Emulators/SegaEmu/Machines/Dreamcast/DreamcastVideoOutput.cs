using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Dreamcast;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D11;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastVideoOutput : IDisposable
{
    private readonly List<byte> _rgb = [];
    private bool _initialized;

    internal double VerticalRefreshRate => PvrScanGenerator.VerticalRefreshRate;

    internal void Initialize()
    {
        DreamcastSettings.Display.Width = 640;
        DreamcastSettings.Display.Height = 480;
        PvrConfiguration.RendererType = PvrRenderType.DirectX11;
        PvrDx11Context.Create(0);
        bool ready = false;
        try
        {
            PvrRenderer.Backend = PvrDx11Renderer.Create();
            if (!PvrRenderer.Init())
                throw new PvrRendererException("Direct3D 11 initialization failed");
            _initialized = true;
            ready = true;
        }
        finally
        {
            if (!ready)
                ReleaseRenderer();
        }
    }

    internal VideoFrame? Capture(long sequence, TimeSpan timestamp)
    {
        _rgb.Clear();
        int width = 0;
        int height = 0;
        if (PvrRenderer.Backend?.GetLastFrame(_rgb, ref width, ref height) != true)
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
        if (!_initialized)
            return;
        _initialized = false;
        ReleaseRenderer();
    }

    private static void ReleaseRenderer()
    {
        try
        {
            PvrRenderer.Term();
        }
        finally
        {
            PvrGraphicsContext.Term();
        }
    }
}
