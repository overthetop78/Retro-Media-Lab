namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private static bool IsUbcRegister(uint address) => address switch
    {
        >= 0xffffff40 and <= 0xffffff49 => true,
        >= 0xffffff60 and <= 0xffffff69 => true,
        >= 0xffffff70 and <= 0xffffff79 => true,
        _ => false
    };
}
