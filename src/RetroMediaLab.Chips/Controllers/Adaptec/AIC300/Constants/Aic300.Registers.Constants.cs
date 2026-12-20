namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

internal static class Aic300RegisterConstants
{
    public const byte HostData = 0x50;
    public const byte HostInterfaceControl = 0x52;
    public const byte DmaControl = 0x53;
    public const byte BufferSize = 0x54;
    public const byte ResetControl = 0x59;
    public const byte ReadPointerLow = 0x5a;
    public const byte ReadPointerHigh = 0x5b;
    public const byte WritePointerLow = 0x5c;
    public const byte WritePointerHigh = 0x5d;
    public const byte StopPointerLow = 0x5e;
    public const byte StopPointerHigh = 0x5f;
    public const byte CpuBuffer = 0x70;
    public const byte WriteLatch = 0x04;
    public const byte ReadLatch = 0x08;
    public const byte ReadPeripheral = 0x10;
    public const byte DmaDone = 0x20;
    public const byte EnableInitiator = 0x40;
    public const byte EnableTarget = 0x80;
    public const byte WritableDmaControl = WriteLatch | ReadLatch | ReadPeripheral | EnableInitiator | EnableTarget;
    public const byte HoldReset = 0x01;
}
