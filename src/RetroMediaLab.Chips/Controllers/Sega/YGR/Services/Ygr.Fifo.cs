using RetroMediaLab.Chips.Controllers.Sega.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sega.YGR;


public sealed partial class Ygr{

    private ushort ReadFifo()
    {
        int pointer = _fifoReadPointer;
        if ((_transferControl & 4) != 0)
            Debug.Assert(_fifoCount > 0);

        _fifoReadPointer++;
        _fifoReadPointer &= FifoMask;
        _fifoCount--;
        if (_fifoCount < 0)
            _fifoCount = 0;

        return _fifo[pointer];
    }

    private void WriteFifo(ushort value)
    {
        Debug.Assert(_fifoCount != FifoSize);
        _fifo[_fifoWritePointer++] = value;
        _fifoWritePointer &= FifoMask;
        _fifoCount++;
    }

    private bool FifoFull() => _fifoCount == FifoSize;

    private bool FifoEmpty() => _fifoCount == 0;
}
