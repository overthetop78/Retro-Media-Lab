using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Contracts;

[Flags]
public enum Aic300DmaControl : byte
{
    WriteLatch = Aic300RegisterConstants.WriteLatch,
    ReadLatch = Aic300RegisterConstants.ReadLatch,
    ReadPeripheral = Aic300RegisterConstants.ReadPeripheral,
    Done = Aic300RegisterConstants.DmaDone,
    EnableInitiator = Aic300RegisterConstants.EnableInitiator,
    EnableTarget = Aic300RegisterConstants.EnableTarget
}
