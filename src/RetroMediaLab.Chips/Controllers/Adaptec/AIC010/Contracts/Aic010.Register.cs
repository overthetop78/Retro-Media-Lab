using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Contracts;

public enum Aic010Register : byte
{
    EccControl = Aic010RegisterConstants.EccControl,
    MiddleSyndrome = Aic010RegisterConstants.MiddleSyndrome,
    HighSyndrome = Aic010RegisterConstants.HighSyndrome,
    FirstPolynomial = Aic010RegisterConstants.FirstPolynomial,
    LastPolynomial = Aic010RegisterConstants.LastPolynomial,
    Branch = Aic010RegisterConstants.Branch,
    StartStatus = Aic010RegisterConstants.StartStatus,
    Operation = Aic010RegisterConstants.Operation,
    WriteAddressMark = Aic010RegisterConstants.WriteAddressMark,
    DetectAddressMark = Aic010RegisterConstants.DetectAddressMark,
    GpioControl = Aic010RegisterConstants.GpioControl,
    Gpio = Aic010RegisterConstants.Gpio,
    ClockStack = Aic010RegisterConstants.ClockStack
}
