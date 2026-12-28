namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

internal static class Aic300BufferConstants
{
    internal const int StateVersion = 1;
    public const int HighByteShift = 8;
    public const int PointerLowMask = 0xff;
    public const ushort PointerHighMask = 0xff00;
}
