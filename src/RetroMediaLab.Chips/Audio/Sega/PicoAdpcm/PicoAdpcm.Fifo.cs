namespace RetroMediaLab.Chips.Audio.Sega.PicoAdpcm;

public sealed partial class PicoAdpcm
{
    public int FifoCount => _count;
    // PicoDrive exposes 0x3f - count (bounded at zero), not the 64-byte storage capacity.
    public int FreeBytes => Math.Max(0, 63 - _count);

    private void Push(byte value)
    {
        if (_count == _fifo.Length) return;
        _fifo[(_head + _count) & 63] = value;
        _count++;
    }

    private byte Pop()
    {
        byte value = _fifo[_head];
        _head = (_head + 1) & 63;
        _count--;
        return value;
    }
}
