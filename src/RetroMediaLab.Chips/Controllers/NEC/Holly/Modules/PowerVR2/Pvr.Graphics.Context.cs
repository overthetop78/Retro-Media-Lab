namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal abstract class PvrGraphicsContext : IDisposable
{
    protected PvrGraphicsContext(PvrGraphicsModule module, PvrDisplaySettings displaySettings, nint window, nint display = 0, bool directXColorOrder = false)
    {
        Module = module;
        DisplaySettings = displaySettings;
        TexturePalette = new PvrTexturePalette(directXColorOrder);
        Window = window;
        Display = display;
        Events.Listen(PvrEvent.Pause, OnEvent, this);
        Events.Listen(PvrEvent.Terminate, OnEvent, this);
    }

    protected nint Window { get; private set; }
    protected nint Display { get; private set; }
    internal PvrImGuiDriver? ImGuiDriver { get; private protected set; }
    internal PvrRenderBackend? Renderer;
    internal PvrTexturePalette TexturePalette { get; }
    internal PvrGraphicsModule Module { get; }
    internal PvrCustomTexture CustomTextures => Module.CustomTextures;
    internal PvrEventManager Events => Module.Events;
    internal PvrDisplaySettings DisplaySettings { get; }

    internal virtual void Resize()
    {
    }

    internal abstract string DriverName { get; }
    internal abstract string DriverVersion { get; }
    internal abstract bool IsAmd { get; }
    internal virtual bool HasPerPixel => false;

    internal virtual void SetSwapInterval(int interval)
    {
    }

    internal void SetWindow(nint window, nint display = 0)
    {
        Window = window;
        Display = display;
    }

    internal void GetWindow(out nint window, out nint display)
    {
        window = Window;
        display = Display;
    }

    public virtual void Dispose()
    {
        try
        {
            Events.Unlisten(PvrEvent.Pause, OnEvent, this);
        }
        finally
        {
            Events.Unlisten(PvrEvent.Terminate, OnEvent, this);
        }
    }

    private static void OnEvent(PvrEvent kind, object argument) => ((PvrGraphicsContext)argument).SetSwapInterval(1);
}
