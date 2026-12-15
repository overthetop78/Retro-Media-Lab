namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    private const int FifoSize = 4096;
    private const int FifoMask = FifoSize - 1;

    private const ushort FifoResetMask = 0x0002;

    private const int WordTransferCount = 1;
    private const int LongTransferCount = 2;
}
