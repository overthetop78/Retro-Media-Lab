using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;

internal static class Acb4000FirmwareBufferConstants
{
    internal const byte HostTargetControl = Aic300RegisterConstants.EnableInitiator | Aic300RegisterConstants.EnableTarget;
    internal const byte HostReadPreparation = HostTargetControl | Aic300RegisterConstants.ReadPeripheral;
    internal const byte HostReadControl = HostReadPreparation | Aic300RegisterConstants.ReadLatch;
    internal const byte HostWriteControl = HostTargetControl | Aic300RegisterConstants.WriteLatch;
    internal const byte FirmwareBufferSize = 0x03;
    internal const byte FirmwareDmaControl = Aic300RegisterConstants.EnableInitiator;
}
