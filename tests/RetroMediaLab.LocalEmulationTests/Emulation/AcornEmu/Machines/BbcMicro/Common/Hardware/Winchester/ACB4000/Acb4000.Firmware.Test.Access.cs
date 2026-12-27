using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;

namespace RetroMediaLab.Tests.Emulation.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000;

internal static class Acb4000FirmwareTestAccess
{
    internal static Aic010Ecc CreateFirmwareEcc()
    {
        var ecc = new Aic010Ecc();
        ecc.Reset();
        var taps = Acb4000ErrorCheckConstants.Polynomial >> 1;
        for (var register = Aic010EccConstants.FirstPolynomialRegister;
            register <= Aic010EccConstants.LastPolynomialRegister;
            register++, taps >>= Aic010EccConstants.BitsPerByte)
        {
            ecc.WritePolynomial(register, (byte)taps);
        }
        ecc.WriteControl(Aic010EccConstants.Length32);
        return ecc;
    }
}
