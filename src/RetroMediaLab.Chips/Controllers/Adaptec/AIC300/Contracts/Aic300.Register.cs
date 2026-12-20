using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Contracts;

/// <summary>Register addresses on the external processor bus.</summary>
public enum Aic300Register : byte
{
    HostData = Aic300RegisterConstants.HostData,
    HostInterfaceControl = Aic300RegisterConstants.HostInterfaceControl,
    DmaControl = Aic300RegisterConstants.DmaControl,
    BufferSize = Aic300RegisterConstants.BufferSize,
    ResetControl = Aic300RegisterConstants.ResetControl,
    ReadPointerLow = Aic300RegisterConstants.ReadPointerLow,
    ReadPointerHigh = Aic300RegisterConstants.ReadPointerHigh,
    WritePointerLow = Aic300RegisterConstants.WritePointerLow,
    WritePointerHigh = Aic300RegisterConstants.WritePointerHigh,
    StopPointerLow = Aic300RegisterConstants.StopPointerLow,
    StopPointerHigh = Aic300RegisterConstants.StopPointerHigh,
    CpuBuffer = Aic300RegisterConstants.CpuBuffer
}
