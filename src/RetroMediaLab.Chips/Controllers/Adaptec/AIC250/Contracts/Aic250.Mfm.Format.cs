using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Contracts;

/// <summary>Encoding of the serial clock/data output and address-mark pattern.</summary>
public static class Aic250MfmFormat
{
    public const int BitsPerByte = Aic250MfmConstants.BitsPerByte;
    public const int CellsPerBit = Aic250MfmConstants.CellsPerBit;
    public const int CellsPerByte = Aic250MfmConstants.CellsPerByte;
    public const ushort MissingClockA1 = Aic250MfmConstants.MissingClockA1;
    public const int ClockCellShift = Aic250WriteEncoderConstants.ClockCellShift;
}
