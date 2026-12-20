using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static class AicaDiagnostics
{
    internal static void Verify(bool condition,
        [CallerArgumentExpression(nameof(condition))] string expression = "",
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        if (!condition)
            AicaConfiguration.Host.VerifyCondition(false, expression, function, file, line);
    }
}
