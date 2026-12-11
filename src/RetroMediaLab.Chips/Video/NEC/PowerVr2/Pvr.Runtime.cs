using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.Sega.Maple;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;

public static partial class PvrMachineLink
{
    public static void Bind(Action vblank, Func<Sh4Execution> getExecution) =>
        PvrRuntime.BindMachine(vblank, () => getExecution().Executor);

    public static int RenderEndEventId => PvrScanGenerator.RenderEndScheduleId;
    public static int VblankEventId => PvrScanGenerator.VblankScheduleId;

    public static void Init() => PvrCore.Init();
    public static void Reset(bool hard) => PvrCore.Reset(hard);
    public static void Term() => PvrCore.Term();
    public static void CancelEmulationWait() => PvrRenderer.CancelEmulationWait();
    public static bool SingleFrame(bool enabled) => PvrRenderer.SingleFrame(enabled);
    public static void WakeRenderConsumer() => PvrRenderer.WakeRenderConsumer();
    public static void RenderUntilProducerStops(Func<bool> producerStopped) =>
        PvrRenderer.RenderUntilProducerStops(producerStopped);
    public static void SetBorderColor(uint color) => PvrRegisters.VO_BORDER_COL.full = color;
    public static void SampleLightGunPosition(int x, int y) => PvrScanGenerator.ReadLightgunPosition(x, y);

    public static void ConfigureAssetStorage(string systemDirectory, string contentDirectory) =>
        PvrRuntime.ConfigureAssetStorage(systemDirectory, contentDirectory);

    public static bool InitCustomTextures() => PvrCustomTexture.Instance.Init();
    public static void TerminateCustomTextures() => PvrCustomTexture.Instance.Terminate();
    public static bool HasPreloadedCustomTextures() => PvrCustomTexture.Instance.Preloaded();

    public static void Serialize(BinaryWriter writer, bool rollback, bool dryRun) => PvrCore.Serialize(writer, rollback, dryRun);
    public static void Deserialize(BinaryReader reader, int version, bool rollback) => PvrCore.Deserialize(reader, version, rollback);
    public static void Broadcast(PvrMachineEvent kind) => PvrRuntime.Events.Broadcast((PvrEvent)kind);
}

public enum PvrMachineEvent
{
    Start = (int)PvrEvent.Start,
    Pause = (int)PvrEvent.Pause,
    Resume = (int)PvrEvent.Resume,
    Terminate = (int)PvrEvent.Terminate,
    LoadState = (int)PvrEvent.LoadState,
    VBlank = (int)PvrEvent.VBlank,
    Network = (int)PvrEvent.Network,
    DiscChange = (int)PvrEvent.DiscChange,
    LocaleChange = (int)PvrEvent.LocaleChange,
}

internal static partial class PvrRuntime
{
    private static Action _vblank = null!;
    private static Func<Sh4Executor> _getExecutor = null!;

    internal static DisplaySettings Display { get; } = new();
    internal sealed class DisplaySettings
    {
        internal int Width { get; set; } = 640;
        internal int Height { get; set; } = 480;
        internal float PointScale { get; set; } = 1f;
        internal float RefreshRate { get; set; }
        internal float Dpi { get; set; } = 96f;
        internal float UiScale { get; set; } = 1f;
    }
    internal static int DisplayWidth { get => Display.Width; set => Display.Width = value; }
    internal static int DisplayHeight { get => Display.Height; set => Display.Height = value; }
    internal static float DisplayRefreshRate => Display.RefreshRate;
    internal static float DisplayUiScale => Display.UiScale;
    internal static Sh4Platform Platform => Sh4DreamcastRuntime.Platform;
    internal static Sh4Scheduler Scheduler => Sh4DreamcastRuntime.Scheduler;
    internal static Sh4Executor Sh4Executor => _getExecutor();
    internal static string ContentGameId => Sh4DreamcastRuntime.Content.GameId;
    internal static bool FastForwardMode => Sh4DreamcastRuntime.FastForwardMode;
    internal static bool IsLightgunGame => MapleSettings.Input.LightGunGame;
    internal static bool IsFourPlayerGame => MapleSettings.Input.FourPlayerGames;

    internal static void BindMachine(Action vblank, Func<Sh4Executor> getExecutor)
    {
        _vblank = vblank;
        _getExecutor = getExecutor;
    }

    internal static void Vblank() => _vblank();

    internal static bool IsDirectX(PvrRenderType renderer) => renderer is
        PvrRenderType.DirectX11 or PvrRenderType.DirectX11Oit;

    internal static ulong GetTimeMs() => (ulong)Environment.TickCount64;

    internal static uint GetVramOffset(nuint address) => PvrMemory.GetHostOffset(address);

    internal static string GetFileExtension(string name)
    {
        int dot = name.LastIndexOf('.');
        return dot < 0 ? string.Empty : name[(dot + 1)..].ToLowerInvariant();
    }

    internal static void Verify(
        bool condition,
        [CallerArgumentExpression(nameof(condition))] string expression = "",
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0) => Sh4HostRuntime.Verify(condition, expression, function, file, line);

    internal static void Die(
        string reason,
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0) => Sh4HostRuntime.Die(reason, function, file, line);

    internal static void Warn(string message) => Trace.TraceWarning(message);

    internal static string Translate(string message) => Sh4HostNotifications.Translate(message);

    internal static class Log
    {
        internal static void Debug(string format, params object?[] arguments) =>
            Trace.TraceInformation(format, arguments);

        internal static void Info(string format, params object?[] arguments) =>
            Trace.TraceInformation(format, arguments);

        internal static void Notice(string format, params object?[] arguments) =>
            Trace.TraceInformation(format, arguments);

        internal static void Warn(string format, params object?[] arguments) =>
            Trace.TraceWarning(format, arguments);

        internal static void Error(string format, params object?[] arguments) =>
            Trace.TraceError(format, arguments);
    }
}
