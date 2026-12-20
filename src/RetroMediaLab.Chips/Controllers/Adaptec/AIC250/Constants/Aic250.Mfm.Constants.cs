namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
internal static class Aic250MfmConstants
{
    public const int BitsPerByte = 8;
    public const int CellsPerBit = 2;
    public const int CellsPerByte = BitsPerByte * CellsPerBit;
    public const ushort MissingClockA1 = 0x4489;
}
