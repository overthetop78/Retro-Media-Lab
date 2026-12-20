namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static partial class Sh4Machine
{
    public static void EnterHostFloatingPointMode() => Sh4Context.SetDefaultRoundingMode();
    public static void RestoreGuestFloatingPointMode() => Sh4DreamcastRuntime.Context.RestoreHostRoundingMode();
}
