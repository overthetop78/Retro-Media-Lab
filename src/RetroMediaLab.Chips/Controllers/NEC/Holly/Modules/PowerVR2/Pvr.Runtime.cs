using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;



namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;





internal static partial class PvrRuntime
{
    private static Action _vblank = null!;
    private static Action _stopCpu = null!;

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
    internal static IHollyClock Scheduler => HollyChip.GraphicsClock;
    internal static void StopCpu() => _stopCpu();
    internal static string ContentGameId => global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsHostInputs.ContentGameId();
    internal static bool FastForwardMode => global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsHostInputs.FastForward();
    internal static bool IsLightgunGame => HollyChip.GraphicsIsLightGunGame;
    internal static bool IsFourPlayerGame => HollyChip.GraphicsIsFourPlayerGame;

    internal static void BindMachine(Action vblank, Action stopCpu)
    {
        _vblank = vblank;
        _stopCpu = stopCpu;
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
        [CallerLineNumber] int line = 0) => global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsVerify(condition, expression, function, file, line);

    internal static void Die(
        string reason,
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0) => global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsFail(reason, function, file, line);

    internal static void Warn(string message) => Trace.TraceWarning(message);

    internal static string Translate(string message) => global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsHostInputs.Translate(message);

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
