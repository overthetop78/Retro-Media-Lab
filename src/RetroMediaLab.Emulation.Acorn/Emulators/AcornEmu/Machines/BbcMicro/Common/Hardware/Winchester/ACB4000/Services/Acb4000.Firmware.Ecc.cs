using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
public sealed partial class Acb4000
{
    private void InitializeEcc() => _aic.ConfigureErrorCheck(
        Constants.Acb4000ErrorCheckConstants.Polynomial, (byte)Aic010EccLength.Bits32);
}
