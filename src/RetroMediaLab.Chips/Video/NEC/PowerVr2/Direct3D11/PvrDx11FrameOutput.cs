using RetroMediaLab.Chips.Dreamcast;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D11;

public sealed class PvrDx11FrameOutput : IDisposable
{
    private bool _initialized;

    public double VerticalRefreshRate => PvrScanGenerator.VerticalRefreshRate;

    public void Initialize(int width, int height)
    {
        if (_initialized)
            throw new InvalidOperationException("The renderer is already initialized.");

        bool ready = false;
        try
        {
            DreamcastSettings.Display.Width = width;
            DreamcastSettings.Display.Height = height;
            PvrConfiguration.RendererType = PvrRenderType.DirectX11;
            PvrDx11Context.Create(0);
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

    public bool TryCopyLastFrame(List<byte> rgb, out int width, out int height)
    {
        width = 0;
        height = 0;
        return _initialized && PvrRenderer.Backend?.GetLastFrame(rgb, ref width, ref height) == true;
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
