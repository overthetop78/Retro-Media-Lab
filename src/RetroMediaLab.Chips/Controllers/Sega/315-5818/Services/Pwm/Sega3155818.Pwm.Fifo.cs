namespace RetroMediaLab.Chips.Controllers.Sega.Chip3155818;

public sealed partial class Sega3155818
{
    private void Push(int channel, ushort value)
    {
        if (_count[channel] == PwmFifoDepth)
        {
            _head[channel] = (_head[channel] + 1) % PwmFifoDepth;
            _count[channel]--;
        }
        int index = channel * PwmFifoDepth + (_head[channel] + _count[channel]) % PwmFifoDepth;
        _fifo[index] = (ushort)((value - 1) & PwmSampleMask);
        _count[channel]++;
    }
}
