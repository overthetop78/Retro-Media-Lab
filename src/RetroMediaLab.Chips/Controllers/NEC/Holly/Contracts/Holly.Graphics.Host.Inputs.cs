namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed record HollyGraphicsHostInputs(
    Func<bool> FastForward,
    Func<string> ContentGameId,
    Func<string> ContentPath,
    Func<string, string> WritableDataPath,
    Func<string, string> Translate,
    Action EnterHostFloatingPointMode,
    Action RestoreGuestFloatingPointMode);
