using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Contracts;

[Flags]
public enum Aic300ResetControl : byte
{
    HoldReset = Aic300RegisterConstants.HoldReset
}
