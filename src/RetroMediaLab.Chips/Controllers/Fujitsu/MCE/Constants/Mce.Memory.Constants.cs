namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private const int ProgramRamSize = 0x80000;
    private const int WordRamSize = 0x40000;
    private const int WordRamBankSize = 0x20000;
    private const int CdcWindowSize = 0x4000;
    private const int CdcWindowByteMask = CdcWindowSize - 1;
    private const int CdcWindowWordMask = CdcWindowSize - 2;
    private const uint ProgramRamByteMask = ProgramRamSize - 1;
    private const uint ProgramRamWordMask = ProgramRamSize - 2;
    private const int CellAddressTableSize = 32768;
    private const uint CellTableAddressMask = CellAddressTableSize - 1;
    private const uint CellWordLaneMask = 0x10002;
    private const uint CellByteLaneMask = 0x10003;
    private const int CellFirstBoundary = 16384;
    private const int CellSecondBoundary = 24576;
    private const int CellThirdBoundary = 28672;
    private const int CellFourthBoundary = 30720;
    private const int CellThirdBase = 0x8000;
    private const int CellFourthBase = 0xc000;
    private const int CellFifthBase = 0xe000;
    private const int WordRamInterleavedWords = WordRamSize / sizeof(uint);
    private const uint SubRegisterAreaBit = 0x8000;
    private const uint PcmAddressMask = 0x1fff;
    private const int DotBank0 = 0;
    private const int DotBank1 = 1;
    private const uint DotAddressMask = 0x1FFFF;
    private const int WordRamByteOrderXor = 1;
}
