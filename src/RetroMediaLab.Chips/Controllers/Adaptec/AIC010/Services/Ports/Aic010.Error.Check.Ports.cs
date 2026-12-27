using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010
{
    public bool EccShiftPending => Ecc.ShiftPending;
    public bool EccResetAsserted => Ecc.ResetAsserted;
    public uint EccPolynomial => Ecc.Polynomial;
    public event Action<bool>? EccResetChanged
    {
        add => Ecc.ResetChanged += value;
        remove => Ecc.ResetChanged -= value;
    }

    public bool TryClockEccReference(bool readGate, bool writeGate)
        => Ecc.TryClockReference(readGate, writeGate);

    public void ConfigureErrorCheck(uint polynomial, byte control)
    {
        Ecc.Reset();
        var taps = polynomial >> 1;
        for (var register = Aic010EccConstants.FirstPolynomialRegister;
            register <= Aic010EccConstants.LastPolynomialRegister;
            register++, taps >>= Aic010EccConstants.BitsPerByte)
        {
            Ecc.WritePolynomial(register, (byte)taps);
        }
        Ecc.WriteControl(control);
    }
}
