using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    private ushort ReadFifo()
    {
        int pointer = _fifoReadPointer;

        if ((_transferControl & TransferEnableMask) != 0)
            Debug.Assert(_fifoCount > 0);

        _fifoReadPointer = (pointer + 1) & FifoMask;

        if (_fifoCount > 0)
            _fifoCount--;

        return _fifo[pointer];
    }
}
