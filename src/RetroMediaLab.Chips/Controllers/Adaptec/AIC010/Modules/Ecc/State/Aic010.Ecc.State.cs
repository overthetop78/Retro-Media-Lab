using Aic010EccConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Constants.Aic010EccConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services;

internal sealed partial class Aic010Ecc
{
    private uint _taps;
    private uint _syndrome;
    private byte _control = Aic010EccConstants.Reset;
    private bool _shiftPending;
    private uint _polynomial = 1;
    private uint _visibleMask = Aic010EccConstants.Mask16;
    private uint _feedbackPolynomial = 1U << Aic010EccConstants.LowBit16;
    private bool _dataClockEnabled;

    private uint[]? _byteTable;
    private uint _tablePolynomial;
}
