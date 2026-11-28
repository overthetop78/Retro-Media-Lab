using System.Diagnostics;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;

internal static partial class PvrRuntime
{
    private static Action _vblank = null!;
    private static Func<Sh4Executor> _getExecutor = null!;

    internal static DreamcastSettings.DisplaySettings Display => DreamcastSettings.Display;
    internal static int DisplayWidth { get => Display.Width; set => Display.Width = value; }
    internal static int DisplayHeight { get => Display.Height; set => Display.Height = value; }
    internal static float DisplayRefreshRate => Display.RefreshRate;
    internal static float DisplayUiScale => Display.UiScale;
    internal static Sh4Platform Platform => DreamcastSettings.Platform;
    internal static Sh4Scheduler Scheduler => Sh4DreamcastRuntime.Scheduler;
    internal static Sh4Executor Sh4Executor => _getExecutor();
    internal static string ContentGameId => DreamcastSettings.Content.GameId;
    internal static bool FastForwardMode => DreamcastSettings.Input.FastForwardMode;
    internal static bool IsLightgunGame => DreamcastSettings.Input.LightGunGame;
    internal static bool IsFourPlayerGame => DreamcastSettings.Input.FourPlayerGames;

    internal static void BindMachine(Action vblank, Func<Sh4Executor> getExecutor)
    {
        _vblank = vblank;
        _getExecutor = getExecutor;
    }

    internal static void Vblank() => _vblank();

    internal static bool IsDirectX(PvrRenderType renderer) => renderer is
        PvrRenderType.DirectX9 or PvrRenderType.DirectX11 or PvrRenderType.DirectX11Oit;

    internal static ulong GetTimeMs() => (ulong)Environment.TickCount64;

    internal static uint GetVramOffset(nuint address) => Sh4AddressSpace.GetVramOffset(address);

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
