using RetroMediaLab.Chips.Controllers.Hitachi.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;
public sealed partial class Ygr
{
    private ushort ReadFifo()
    {
        int pointer = _fifoReadPointer;
        if ((_transferControl & 4) != 0)
            Debug.Assert(_fifoCount > 0);
        _fifoReadPointer = (pointer + 1) & FifoMask;
        if (_fifoCount > 0)
            _fifoCount--;
        return _fifo[pointer];
    }

    private void WriteFifo(ushort value)
    {
        if (_fifoCount >= FifoSize)
            return;
        int pointer = _fifoWritePointer;
        _fifo[pointer] = value;
        _fifoWritePointer = (pointer + 1) & FifoMask;
        _fifoCount++;
    }

    private bool FifoFull() => _fifoCount >= FifoSize;
    private bool FifoEmpty() => _fifoCount == 0;
}
