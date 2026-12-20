namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed partial class Sh4Machine
{
    public static void EnterHostFloatingPointMode() => Sh4Context.SetDefaultRoundingMode();
    public void RestoreGuestFloatingPointMode() => Runtime.Context.RestoreHostRoundingMode();
}
