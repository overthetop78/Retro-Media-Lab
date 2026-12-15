namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    private const ushort TransferDirectionMask = 0x0001;
    private const ushort TransferEnableMask = 0x0004;

    private const int WordTransferCount = 1;
    private const int LongTransferCount = 2;
}
