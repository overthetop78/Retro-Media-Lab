namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants;

/// <summary>Organisation ARM 26 bits : registres, alignement, adressage et état.</summary>
internal static partial class Arm26Constants
{
    public const int RegisterCount = 16;
    public const int ModeCount = 4;
    public const int StackRegister = 13;
    public const int LinkRegister = 14;
    public const int ProgramCounter = 15;
    public const int FiqFirstBankedRegister = 8;
    public const int FiqBankedRegisters = 7;
    public const int ExceptionBankedRegisters = 2;
    public const int WordBytes = 4;
    public const int ByteBits = 8;
    public const int WordBits = 32;
    public const int PipelineWords = 2;
    public const uint AddressMask = 0x03fffffc;
    public const uint ModeMask = 0x00000003;
    public const uint Negative = 0x80000000;
    public const uint Zero = 0x40000000;
    public const uint Carry = 0x20000000;
    public const uint Overflow = 0x10000000;
    public const uint IrqDisable = 0x08000000;
    public const uint FiqDisable = 0x04000000;
    public const uint FlagsMask = Negative | Zero | Carry | Overflow;
    public const uint StatusMask = FlagsMask | IrqDisable | FiqDisable | ModeMask;
    public const uint ByteMask = 0xff;
    public const uint RegisterMask = 0xf;
    public const uint RegisterListMask = 0xffff;
    public const uint AddressByteMask = 0x03ffffff;
    public const uint WordAlignmentMask = 3;
    public const int BranchReturnOffset = WordBytes;
    public const int ExceptionReturnOffset = WordBytes;
    public const int AbortReturnOffset = WordBytes * 2;
    public const int OperandPcOffset = WordBytes * 2;
    public const int StoredPcOffset = WordBytes * 3;
}
