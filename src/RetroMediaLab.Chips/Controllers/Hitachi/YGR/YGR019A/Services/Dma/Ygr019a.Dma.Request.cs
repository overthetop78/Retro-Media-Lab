using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool DreqAsserted()
    {
        int control = _transferControl;

        if ((control & TransferEnableMask) == 0)
            return false;

        return (control & TransferDirectionMask) != 0
            ? _fifoCount != 0
            : _fifoCount < FifoSize;
    }
}
