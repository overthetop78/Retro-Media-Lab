using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using E = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010EccConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
public sealed partial class Acb4000
{
    private void InitializeEcc() => ConfigureFirmwareEcc(_aic.Ecc);
    internal static Aic010Ecc CreateFirmwareEcc()
    {
        var ecc = new Aic010Ecc();
        ConfigureFirmwareEcc(ecc);
        return ecc;
    }
    private static void ConfigureFirmwareEcc(Aic010Ecc ecc)
    {
        ecc.Reset();
        var taps = Constants.Acb4000ErrorCheckConstants.Polynomial >> 1;
        for (var register = E.FirstPolynomialRegister; register <= E.LastPolynomialRegister; register++, taps >>= E.BitsPerByte)
            ecc.WritePolynomial(register, (byte)taps);
        ecc.WriteControl(E.Length32);
    }
}
