using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal abstract class PvrGraphicsContext : IDisposable
{
    protected PvrGraphicsContext(nint window, nint display = 0)
    {
        Window = window;
        Display = display;
        Instance = this;
        PvrRuntime.Events.Listen(PvrEvent.Pause, OnEvent, this);
        PvrRuntime.Events.Listen(PvrEvent.Terminate, OnEvent, this);
    }

    internal static PvrGraphicsContext? Instance { get; private set; }
    protected nint Window { get; private set; }
    protected nint Display { get; private set; }
    internal PvrImGuiDriver? ImGuiDriver { get; private protected set; }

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

    internal static void Term()
    {
        if (Instance is { } instance)
        {
            instance.Dispose();
            Debug.Assert(Instance is null);
        }
    }

    public virtual void Dispose()
    {
        try
        {
            PvrRuntime.Events.Unlisten(PvrEvent.Pause, OnEvent, this);
        }
        finally
        {
            PvrRuntime.Events.Unlisten(PvrEvent.Terminate, OnEvent, this);
            Instance = null;
        }
    }

    private static void OnEvent(PvrEvent kind, object argument) => ((PvrGraphicsContext)argument).SetSwapInterval(1);
}
