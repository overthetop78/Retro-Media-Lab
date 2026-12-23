namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

public sealed record AicaHostInputs(
    Func<bool> RollbackEnabled,
    Action<bool, string, string, string, int> VerifyCondition);
