namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private const int PixelPriorityTableSize = 262144;
    private const int PackedPixelValues = 256;
    private const int StampCellTableSize = 256;
    private const int StampPixelTableSize = 512;
    private const int PriorityUnderwriteOffset = 0x10000;
    private const int PriorityOverwriteOffset = 0x20000;
    private const int PriorityKeepOffset = 0x30000;
    private const int PixelMask = 0x0F;
    private const int HighPixelMask = 0xF0;
    private const int PixelBits = 4;
    private const int PackedPixelAddressShift = 1;
    private const int PriorityMask = 3;
    private const int PriorityTableShift = 16;
    private const int PreviousPixelTableShift = 8;
}
