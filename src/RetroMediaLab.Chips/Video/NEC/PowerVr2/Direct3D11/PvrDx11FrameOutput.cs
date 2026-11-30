using RetroMediaLab.Chips.Dreamcast;
using RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D9;
using RetroMediaLab.Chips.Video.NEC.PowerVr2.Vulkan;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D11;

public enum PvrFrameBackend
{
    Direct3D11,
    Direct3D11Oit,
    Direct3D9,
    OpenGl,
    Vulkan,
}

public sealed class PvrDx11FrameOutput : IDisposable
{
    private bool _initialized;

    public double VerticalRefreshRate => PvrScanGenerator.VerticalRefreshRate;

    public void Initialize(int width, int height) => Initialize(width, height, PvrFrameBackend.Direct3D11);

    public void Initialize(int width, int height, PvrFrameBackend backend, nint window = 0,
        Func<string, nint>? getOpenGlProcAddress = null)
    {
        if (_initialized)
            throw new InvalidOperationException("The renderer is already initialized.");
        if (!Enum.IsDefined(backend))
            throw new ArgumentOutOfRangeException(nameof(backend));
        if (window == 0 && backend is PvrFrameBackend.Direct3D9 or PvrFrameBackend.OpenGl or PvrFrameBackend.Vulkan)
            throw new ArgumentException("The selected renderer requires a host window.", nameof(window));
        if (backend == PvrFrameBackend.OpenGl)
            ArgumentNullException.ThrowIfNull(getOpenGlProcAddress);

        bool ready = false;
        try
        {
            PvrRuntime.Display.Width = width;
            PvrRuntime.Display.Height = height;
            switch (backend)
            {
                case PvrFrameBackend.Direct3D11:
                case PvrFrameBackend.Direct3D11Oit:
                    bool oit = backend == PvrFrameBackend.Direct3D11Oit;
                    PvrConfiguration.RendererType = oit ? PvrRenderType.DirectX11Oit : PvrRenderType.DirectX11;
                    PvrDx11Context.Create(window);
                    PvrRenderer.Backend = oit ? PvrDx11OitRenderer.Create() : PvrDx11Renderer.Create();
                    break;
                case PvrFrameBackend.Direct3D9:
                    PvrConfiguration.RendererType = PvrRenderType.DirectX9;
                    PvrDx9Context.Create(window, 0);
                    PvrRenderer.Backend = PvrDx9Renderer.Create();
                    break;
                case PvrFrameBackend.OpenGl:
                    PvrConfiguration.RendererType = PvrRenderType.OpenGL;
                    _ = new PvrGlGraphicsContext(window, 0, getOpenGlProcAddress!, static () => { }, static _ => { });
                    PvrRenderer.Backend = PvrGles.CreateRenderer();
                    break;
                case PvrFrameBackend.Vulkan:
                    PvrConfiguration.RendererType = PvrRenderType.Vulkan;
                    PvrVulkanContext.Create(window, 0);
                    PvrRenderer.Backend = PvrVulkanRenderer.Create();
                    break;
            }
            if (!PvrRenderer.Init())
                throw new PvrRendererException($"{backend} initialization failed");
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

    public byte[]? ReadVideoFrame(out int width, out int height)
    {
        if (_initialized && PvrRenderer.Backend is PvrDx11Renderer renderer)
            return renderer.ReadVideoFrame(out width, out height);
        width = 0;
        height = 0;
        return null;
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
