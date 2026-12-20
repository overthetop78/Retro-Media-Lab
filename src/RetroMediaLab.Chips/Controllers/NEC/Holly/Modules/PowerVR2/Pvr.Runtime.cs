using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;



namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;





internal static partial class PvrRuntime
{

    internal static bool IsDirectX(PvrRenderType renderer) => renderer is
        PvrRenderType.DirectX11 or PvrRenderType.DirectX11Oit;

    internal static ulong GetTimeMs() => (ulong)Environment.TickCount64;


    internal static string GetFileExtension(string name)
    {
        int dot = name.LastIndexOf('.');
        return dot < 0 ? string.Empty : name[(dot + 1)..].ToLowerInvariant();
    }

    internal static void Warn(string message) => Trace.TraceWarning(message);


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
