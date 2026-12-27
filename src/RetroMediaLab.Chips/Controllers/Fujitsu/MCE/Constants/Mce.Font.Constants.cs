namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private const uint FontOutputStartAddress = 0x50;
    private const uint FontOutputEndByteAddress = 0x57;
    private const uint FontGroupAddressMask = 6;
    private const int FontColorSelectorShift = 2;
    private const int FontColorSelectorMask = 4;
    private const int FontPixelsPerByte = 2;
    private const uint FontOutputEndWordAddress = FontOutputEndByteAddress & ~RegisterByteLaneMask;
}
