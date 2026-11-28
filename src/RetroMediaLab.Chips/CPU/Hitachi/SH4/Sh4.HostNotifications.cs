using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal static class Sh4HostNotifications
{
    internal static Action<string, int, string?>? Display { get; set; }
    internal static Func<string, string>? TranslateMessage { get; set; }

    internal static string Translate(string message) => TranslateMessage?.Invoke(message) ?? message;

    internal static void Notify(string message, int durationMilliseconds, string? detail = null)
    {
        if (Display is { } display)
        {
            display(message, durationMilliseconds, detail);
            return;
        }

        if (detail is null)
            Trace.TraceInformation(message);
        else
            Trace.TraceInformation("{0}: {1}", message, detail);
    }
}
