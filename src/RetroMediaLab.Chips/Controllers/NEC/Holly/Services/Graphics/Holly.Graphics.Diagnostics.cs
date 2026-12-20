using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    private static Action<bool, string, string, string, int>? _graphicsVerify;
    private static Action<string, string, string, int>? _graphicsFail;

    public static void GraphicsBindDiagnostics(
        Action<bool, string, string, string, int> verify,
        Action<string, string, string, int> fail)
    {
        ArgumentNullException.ThrowIfNull(verify);
        ArgumentNullException.ThrowIfNull(fail);
        _graphicsVerify = verify;
        _graphicsFail = fail;
    }

    internal static void GraphicsVerify(bool condition,
        [CallerArgumentExpression(nameof(condition))] string expression = "",
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
        if (!condition)
            (_graphicsVerify ?? throw new InvalidOperationException(HollyGraphicsConstants.DiagnosticsMissing))(
                condition, expression, function, file, line);
    }

    internal static void GraphicsFail(string reason,
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0) =>
        (_graphicsFail ?? throw new InvalidOperationException(HollyGraphicsConstants.DiagnosticsMissing))(
            reason, function, file, line);
}
