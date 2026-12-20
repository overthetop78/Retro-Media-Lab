using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Contracts;

/// <summary>Drive-status input levels supplied by the external board wiring.</summary>
[Flags]
public enum Upd765DrivePins : byte
{
    TwoSided = Upd765Constants.TwoSidedPin,
    TrackZero = Upd765Constants.TrackZeroPin,
    Ready = Upd765Constants.ReadyPin,
    WriteProtected = Upd765Constants.WriteProtectedPin,
    Fault = Upd765Constants.FaultPin
}
