namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    private void WriteFifo(ushort value)
    {
        if (_fifoCount >= FifoSize)
            return;

        int pointer = _fifoWritePointer;

        _fifo[pointer] = value;
        _fifoWritePointer = (pointer + 1) & FifoMask;
        _fifoCount++;
    }
}
