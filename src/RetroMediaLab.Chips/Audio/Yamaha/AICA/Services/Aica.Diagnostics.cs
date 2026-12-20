using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed class AicaDiagnostics
{
    private readonly Aica _aica;

    internal AicaDiagnostics(Aica aica) => _aica = aica;

    internal void Verify(bool condition,
        [CallerArgumentExpression(nameof(condition))] string expression = "",
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        if (!condition)
            _aica.Configuration.Host.VerifyCondition(false, expression, function, file, line);
    }
}
