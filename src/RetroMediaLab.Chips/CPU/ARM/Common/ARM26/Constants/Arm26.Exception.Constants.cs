namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants;

internal static partial class Arm26Constants
{
    public const uint ResetVector = 0x00;
    public const uint UndefinedVector = 0x04;
    public const uint SoftwareInterruptVector = 0x08;
    public const uint PrefetchAbortVector = 0x0c;
    public const uint DataAbortVector = 0x10;
    public const uint AddressExceptionVector = 0x14;
    public const uint IrqVector = 0x18;
    public const uint FiqVector = 0x1c;
}
