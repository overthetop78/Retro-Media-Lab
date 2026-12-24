namespace RetroMediaLab.Chips.Audio.Sega.Chip3155641;

public sealed partial class Sega3155641
{
    public int FifoCount => _count;
    // PicoDrive exposes 0x3f - count (bounded at zero), not the 64-byte storage capacity.
    public int FreeBytes => Math.Max(0, MaximumReportedFreeBytes - _count);

    private void Push(byte value)
    {
        if (_count == _fifo.Length) return;
        _fifo[(_head + _count) & FifoMask] = value;
        _count++;
    }

    private byte Pop()
    {
        byte value = _fifo[_head];
        _head = (_head + 1) & FifoMask;
        _count--;
        return value;
    }
}
