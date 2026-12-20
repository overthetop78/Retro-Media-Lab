using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed partial class PvrGraphicsModule
{
    private Action<bool, string, string, string, int>? _verify;
    private Action<string, string, string, int>? _fail;

    internal void BindDiagnostics(Action<bool, string, string, string, int> verify,
        Action<string, string, string, int> fail)
    {
        ArgumentNullException.ThrowIfNull(verify);
        ArgumentNullException.ThrowIfNull(fail);
        _verify = verify;
        _fail = fail;
    }

    internal void ClearDiagnostics()
    {
        _verify = null;
        _fail = null;
    }

    internal void Verify(bool condition,
        [CallerArgumentExpression(nameof(condition))] string expression = "",
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        if (!condition)
            (_verify ?? throw new InvalidOperationException(HollyGraphicsConstants.DiagnosticsMissing))(
                condition, expression, function, file, line);
    }

    internal void Fail(string reason,
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0) =>
        (_fail ?? throw new InvalidOperationException(HollyGraphicsConstants.DiagnosticsMissing))(
            reason, function, file, line);
}
