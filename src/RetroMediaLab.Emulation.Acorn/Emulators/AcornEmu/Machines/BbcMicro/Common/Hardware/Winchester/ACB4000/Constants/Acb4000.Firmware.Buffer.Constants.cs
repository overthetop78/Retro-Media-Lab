namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;

internal static class Acb4000FirmwareBufferConstants
{
    internal const int HighByteShift = 8;
    internal const byte HostTargetControl = (byte)Aic300DmaControl.EnableInitiator | (byte)Aic300DmaControl.EnableTarget;
    internal const byte HostReadPreparation = HostTargetControl | (byte)Aic300DmaControl.ReadPeripheral;
    internal const byte HostReadControl = HostReadPreparation | (byte)Aic300DmaControl.ReadLatch;
    internal const byte HostWriteControl = HostTargetControl | (byte)Aic300DmaControl.WriteLatch;
    internal const byte FirmwareBufferSize = 0x03;
    internal const byte FirmwareDmaControl = (byte)Aic300DmaControl.EnableInitiator;
}
