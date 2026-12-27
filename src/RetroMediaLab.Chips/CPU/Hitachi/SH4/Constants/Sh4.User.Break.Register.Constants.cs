namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4UserBreakRegisters
{
    private const int RegisterCount = 9;
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
    private const uint Register00WriteMask = uint.MaxValue;
    private const uint Register04WriteMask = 0x0F;
    private const uint Register08WriteMask = 0x007F;
    private const uint Register0CWriteMask = uint.MaxValue;
    private const uint Register10WriteMask = 0x0F;
    private const uint Register14WriteMask = 0x007F;
    private const uint Register18WriteMask = uint.MaxValue;
    private const uint Register1CWriteMask = uint.MaxValue;
    private const uint Register20WriteMask = 0xC4C9;
}
