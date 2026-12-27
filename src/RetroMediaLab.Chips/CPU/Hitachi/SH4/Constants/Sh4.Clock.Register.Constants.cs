namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4ClockGeneratorRegisters
{
    private const int RegisterCount = 5;
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const uint FrequencyMask = 0x0fff;
    private const uint StandbyMask = 0x80;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
}
