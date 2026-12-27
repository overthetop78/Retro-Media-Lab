namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4RealTimeClockRegisters
{
    private const int RegisterCount = 16;
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const int Control2Index = RegisterCount - 1;
    private const uint Control2Reset = 9;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
    private const uint Register04WriteMask = 0x7F;
    private const uint Register08WriteMask = 0x7F;
    private const uint Register0CWriteMask = 0x3F;
    private const uint Register10WriteMask = 0x07;
    private const uint Register14WriteMask = 0x3F;
    private const uint Register18WriteMask = 0x1F;
    private const uint Register1CWriteMask = ushort.MaxValue;
    private const uint Register20WriteMask = byte.MaxValue;
    private const uint Register24WriteMask = byte.MaxValue;
    private const uint Register28WriteMask = 0xBF;
    private const uint Register2CWriteMask = 0x87;
    private const uint Register30WriteMask = 0xBF;
    private const uint Register34WriteMask = 0x9F;
    private const uint Register38WriteMask = 0x99;
    private const uint Register3CWriteMask = byte.MaxValue;
}
