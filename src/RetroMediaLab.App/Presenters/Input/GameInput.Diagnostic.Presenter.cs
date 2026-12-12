using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

namespace RetroMediaLab.App.Presenters.Input;

internal static class GameInputDiagnosticPresenter
{
    internal static string Format(
        GameInputDiagnosticEntry? entry)
    {
        if (entry is null)
            return string.Empty;

        if (string.IsNullOrEmpty(entry.Code))
            return entry.Suffix;

        var arguments = new object[entry.Arguments.Count];

        for (var index = 0; index < arguments.Length; index++)
        {
            var argument = entry.Arguments[index];

            arguments[index] =
                argument is GameInputDiagnosticEntry nested
                    ? Format(nested)
                    : argument ?? string.Empty;
        }

        return LocExtension.Get(
            entry.Code, arguments) + entry.Suffix;
    }

    internal static string Format(
        IEnumerable<GameInputDiagnosticEntry> entries)
        => string.Join(
            Environment.NewLine,
            entries.Select(entry => Format(entry)));
}
