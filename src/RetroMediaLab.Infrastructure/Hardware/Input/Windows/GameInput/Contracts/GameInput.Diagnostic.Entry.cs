namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed record GameInputDiagnosticEntry(
    string Code,
    IReadOnlyList<object?> Arguments,
    string Suffix = "")
{
    internal static GameInputDiagnosticEntry Create(
        string code,
        params object?[] arguments)
        => new(code, arguments);

    internal GameInputDiagnosticEntry Append(string suffix)
        => this with { Suffix = Suffix + suffix };
}
