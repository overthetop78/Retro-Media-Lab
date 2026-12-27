using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;

public enum Aic010EccLength : byte
{
    Bits16 = Aic010EccConstants.Length16,
    Bits24 = Aic010EccConstants.Length24,
    Bits32 = Aic010EccConstants.Length32
}
