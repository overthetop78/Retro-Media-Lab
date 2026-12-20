using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{

    public void GraphicsBind(Action vblank, Action stopCpu) =>
        _graphicsModule.BindExecutionHost(vblank, stopCpu);

    public int GraphicsRenderEndEventId => _graphicsModule.ScanGenerator.RenderEndScheduleId;
    public int GraphicsVblankEventId => _graphicsModule.ScanGenerator.VblankScheduleId;

    public void GraphicsInit() => PvrCore.Init(_graphicsModule);
    public void GraphicsReset(bool hard) => PvrCore.Reset(_graphicsModule.Yuv, hard);
    public void GraphicsTerm()
    {
        try { PvrCore.Term(_graphicsModule); }
        finally
        {
            _graphicsModule.ClearExecutionHost();
            _graphicsModule.ClearPointingInput();
            _graphicsModule.ClearDiagnostics();
            _graphicsModule.ClearClock();
            _graphicsModule.ClearHostInputs();
        }
    }
    public void GraphicsCancelEmulationWait() => _graphicsModule.Renderer.CancelEmulationWait();
    public bool GraphicsSingleFrame(bool enabled) => _graphicsModule.Renderer.SingleFrame(enabled);
    public void GraphicsWakeRenderConsumer() => _graphicsModule.Renderer.WakeRenderConsumer();
    public void GraphicsRenderUntilProducerStops(Func<bool> producerStopped) =>
        _graphicsModule.Renderer.RenderUntilProducerStops(producerStopped);
    public void GraphicsSetBorderColor(uint color) => _graphicsModule.Registers.VO_BORDER_COL.full = color;
    public void GraphicsSampleLightGunPosition(int x, int y) => _graphicsModule.ScanGenerator.ReadLightgunPosition(x, y);

    public void GraphicsConfigureAssetStorage(string systemDirectory, string contentDirectory) =>
        _graphicsModule.Assets.ConfigureAssetStorage(systemDirectory, contentDirectory);

    public bool GraphicsInitCustomTextures() => _graphicsModule.CustomTextures.Init();
    public void GraphicsTerminateCustomTextures() => _graphicsModule.CustomTextures.Terminate();
    public bool GraphicsHasPreloadedCustomTextures() => _graphicsModule.CustomTextures.Preloaded();

    public void GraphicsSerialize(BinaryWriter writer, bool rollback, bool dryRun) => PvrCore.Serialize(_graphicsModule.Yuv, writer, rollback, dryRun);
    public void GraphicsDeserialize(BinaryReader reader, int version, bool rollback) => PvrCore.Deserialize(_graphicsModule.Yuv, reader, version, rollback);
    public void GraphicsBroadcast(PvrMachineEvent kind) => _graphicsModule.Events.Broadcast((PvrEvent)kind);
}
