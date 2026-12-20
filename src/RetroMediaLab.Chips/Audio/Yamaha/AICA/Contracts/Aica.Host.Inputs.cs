namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

public sealed record AicaHostInputs(
    Func<bool> RollbackEnabled,
    Func<int, int> LegacyStatePadding,
    Action<bool, string, string, string, int> VerifyCondition);
