namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4InterruptControllerRegisters
{
    private const int RegisterCount = 5;
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const uint IndependentPinsMask = 0x80;
    private const uint ControlFixedBits = 0x8000;
    private const uint ControlWriteMask = 0x4380;
    private const uint PriorityBWriteMask = 0xfff0;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
}
