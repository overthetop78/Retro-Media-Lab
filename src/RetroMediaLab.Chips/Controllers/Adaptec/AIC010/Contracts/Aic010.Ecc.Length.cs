using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Contracts;

public enum Aic010EccLength : byte
{
    Bits16 = Aic010EccConstants.Length16,
    Bits24 = Aic010EccConstants.Length24,
    Bits32 = Aic010EccConstants.Length32
}
