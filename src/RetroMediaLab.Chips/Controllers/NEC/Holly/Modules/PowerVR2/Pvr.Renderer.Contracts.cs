using System.IO;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal partial struct PvrFramebufferInfo
{
    internal PvrRegisters.FB_R_SIZE_type ReadSize;
    internal PvrRegisters.FB_R_CTRL_type ReadControl;
    internal PvrRegisters.SPG_CONTROL_type SpgControl;
    internal PvrRegisters.SPG_STATUS_type SpgStatus;
    internal uint ReadStart1;
    internal uint ReadStart2;
    internal PvrRegisters.VO_CONTROL_type VideoControl;
    internal PvrRegisters.VO_BORDER_COL_type VideoBorderColor;

    internal void Update(PvrGraphicsModule module)
    {
        ReadSize.full = module.Registers.FB_R_SIZE.full;
        ReadControl.full = module.Registers.FB_R_CTRL.full;
        SpgControl.full = module.Registers.SPG_CONTROL.full;
        SpgStatus.full = module.Registers.SPG_STATUS.full;
        ReadStart1 = module.Registers.FB_R_SOF1;
        ReadStart2 = module.Registers.FB_R_SOF2;
        VideoControl.full = module.Registers.VO_CONTROL.full;
        VideoBorderColor.full = module.Registers.VO_BORDER_COL.full;
    }
}

internal abstract class PvrRenderBackend : IDisposable
{
    internal PvrGraphicsModule Module { get; }
    internal PvrEventManager Events => Module.Events;
    internal PvrDisplaySettings DisplaySettings { get; }
    internal PvrSwapIntervalDetector SwapIntervals { get; }

    protected PvrRenderBackend(PvrGraphicsModule module, PvrDisplaySettings displaySettings)
    {
        Module = module;
        DisplaySettings = displaySettings;
        SwapIntervals = new PvrSwapIntervalDetector(module);
        Events.Listen(PvrEvent.Terminate, OnEvent, this);
        Events.Listen(PvrEvent.LoadState, OnEvent, this);
    }

    public void Dispose()
    {
        try
        {
            Events.Unlisten(PvrEvent.Terminate, OnEvent, this);
        }
        finally
        {
            try { Events.Unlisten(PvrEvent.LoadState, OnEvent, this); }
            finally { SwapIntervals.Dispose(); }
        }
    }

    internal virtual PvrTexturePalette? TexturePalette => null;

    internal abstract bool Init();
    internal abstract void Term();
    internal abstract void Process(TaContext context);
    internal abstract bool Render();
    internal abstract void RenderFramebuffer(in PvrFramebufferInfo info);
    internal virtual bool RenderLastFrame() => false;
    internal virtual bool GetLastFrame(List<byte> data, ref int width, ref int height) => false;
    internal virtual bool Present() => true;
    internal virtual PvrBaseTextureCacheData? GetTexture(TSP tsp, TCW tcw, int area = 0) => null;

    protected internal bool ResetTextureCache;
    protected internal bool ClearLastFrame;
    protected internal bool UpdatePalette = true;
    protected internal bool UpdateFogTable = true;

    private static void OnEvent(PvrEvent @event, object argument)
    {
        var renderer = (PvrRenderBackend)argument;
        renderer.ResetTextureCache = true;
        renderer.UpdatePalette = true;
        renderer.UpdateFogTable = true;
        if (@event == PvrEvent.Terminate)
            renderer.ClearLastFrame = true;
    }
}

internal sealed partial class PvrRenderer
{
    internal partial bool Init();
    internal partial void Term();
    internal partial void Vblank();
    internal unsafe partial void StartRender();
    internal partial int EndRender(int tag, int cycles, int jitter, nint argument);
    internal partial void CancelEmulationWait();
    internal partial bool SingleFrame(in bool enabled);
    internal partial void SwapFrame(uint framebufferReadStart);
    internal partial void SetFramebufferWriteAddress(uint framebufferWriteStart);
    internal partial void Reset();
    internal partial void DisableRollback();
    internal partial void StartRollback();
    internal partial void AllowRollback();
    internal partial void Enable(bool enabled);
    internal partial bool IsEnabled();
    internal partial void Serialize(BinaryWriter serializer);
    internal partial void Deserialize(BinaryReader deserializer, int version);
    internal partial void CheckFramebufferWrite();

    internal void UpdatePalette()
    {
        if (Backend is not null)
            Backend.UpdatePalette = true;
    }

    internal void UpdateFogTable()
    {
        if (Backend is not null)
            Backend.UpdateFogTable = true;
    }
}

internal sealed class PvrRendererException(string reason) : Exception(reason);
