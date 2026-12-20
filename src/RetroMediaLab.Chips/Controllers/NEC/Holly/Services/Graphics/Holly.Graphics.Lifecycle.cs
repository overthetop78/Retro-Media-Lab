using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public static void GraphicsBind(Action vblank, Action stopCpu) =>
        PvrRuntime.BindMachine(vblank, stopCpu);

    public static int GraphicsRenderEndEventId => PvrScanGenerator.RenderEndScheduleId;
    public static int GraphicsVblankEventId => PvrScanGenerator.VblankScheduleId;

    public static void GraphicsInit() => PvrCore.Init();
    public static void GraphicsReset(bool hard) => PvrCore.Reset(hard);
    public static void GraphicsTerm()
    {
        try { PvrCore.Term(); }
        finally
        {
            _graphicsVerify = null;
            _graphicsFail = null;
            _graphicsClock = null;
            _graphicsClockCycles = null;
            _graphicsHostInputs = null;
        }
    }
    public static void GraphicsCancelEmulationWait() => PvrRenderer.CancelEmulationWait();
    public static bool GraphicsSingleFrame(bool enabled) => PvrRenderer.SingleFrame(enabled);
    public static void GraphicsWakeRenderConsumer() => PvrRenderer.WakeRenderConsumer();
    public static void GraphicsRenderUntilProducerStops(Func<bool> producerStopped) =>
        PvrRenderer.RenderUntilProducerStops(producerStopped);
    public static void GraphicsSetBorderColor(uint color) => PvrRegisters.VO_BORDER_COL.full = color;
    public static void GraphicsSampleLightGunPosition(int x, int y) => PvrScanGenerator.ReadLightgunPosition(x, y);

    public static void GraphicsConfigureAssetStorage(string systemDirectory, string contentDirectory) =>
        PvrRuntime.ConfigureAssetStorage(systemDirectory, contentDirectory);

    public static bool GraphicsInitCustomTextures() => PvrCustomTexture.Instance.Init();
    public static void GraphicsTerminateCustomTextures() => PvrCustomTexture.Instance.Terminate();
    public static bool GraphicsHasPreloadedCustomTextures() => PvrCustomTexture.Instance.Preloaded();

    public static void GraphicsSerialize(BinaryWriter writer, bool rollback, bool dryRun) => PvrCore.Serialize(writer, rollback, dryRun);
    public static void GraphicsDeserialize(BinaryReader reader, int version, bool rollback) => PvrCore.Deserialize(reader, version, rollback);
    public static void GraphicsBroadcast(PvrMachineEvent kind) => PvrRuntime.Events.Broadcast((PvrEvent)kind);
}
