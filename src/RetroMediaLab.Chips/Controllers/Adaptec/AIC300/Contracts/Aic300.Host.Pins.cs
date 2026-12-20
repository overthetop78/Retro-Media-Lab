using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Contracts;

/// <summary>Output levels reported by HostOutputState.</summary>
[Flags]
public enum Aic300HostPins : byte
{
    OutputEnable = Aic300HostConstants.HostOutputEnable,
    Select = Aic300HostConstants.HostSelectOutput,
    Busy = Aic300HostConstants.HostBusyOutput
}
