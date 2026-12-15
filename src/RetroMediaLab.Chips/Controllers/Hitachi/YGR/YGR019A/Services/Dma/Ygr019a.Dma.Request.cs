namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public bool DreqAsserted()
    {
        int control = _transferControl;

        if ((control & TransferEnableMask) == 0
            || _fifoCount >= FifoSize)
            return false;

        return (control & TransferDirectionMask) == 0
            || _fifoCount != 0;
    }

    public bool CheckFifoWait(uint offset, int size)
    {
        if (offset > HostFifoMirror)
            return false;

        if ((_transferControl & TransferEnableMask) == 0)
            return false;

        return size switch
        {
            WordTransferCount => _fifoCount == 0,
            LongTransferCount => _fifoCount < LongTransferCount,
            _ => true
        };
    }
}
