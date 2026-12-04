namespace RetroMediaLab.Chips.Audio.Sega.PWM32X;

public sealed partial class Pwm32X
{
    public ushort Read(int offset, uint tick) => ReadAtMasterClockThirds(offset, (long)tick * 3);

    public ushort ReadAtMasterClockThirds(int offset, long time)
    {
        UpdateAtMasterClockThirds(time);
        int Status(int channel) => (_count[channel] == 0 ? 0x4000 : 0) | (_count[channel] == 3 ? 0x8000 : 0);
        return (offset & 14) switch
        {
            0 => _control, 2 => _cycle, 4 => (ushort)Status(0), 6 => (ushort)Status(1),
            8 => (ushort)((_count[0] == 0 && _count[1] == 0 ? 0x4000 : 0) | (_count[0] == 3 || _count[1] == 3 ? 0x8000 : 0)), _ => 0
        };
    }

    public void Write(int offset, ushort value, uint tick) =>
        WriteAtMasterClockThirds(offset, value, (long)tick * 3, 0xffff);

    public void WriteAtMasterClockThirds(int offset, ushort value, long time, ushort mask)
    {
        UpdateAtMasterClockThirds(time);
        ushort Merge(ushort previous) => (ushort)((previous & ~mask) | (value & mask));
        switch (offset & 14)
        {
            case 0:
                _control = (ushort)(Merge(_control) & 0xf9f);
                if ((mask & 0x0f00) != 0) _periods = 0;
                if ((_control & 15) == 0) PublishOutput((uint)(time / 3), 0, 0);
                if ((_control & 0x80) == 0) { _dmaRequest = false; InterruptChanged?.Invoke(); }
                break;
            case 2:
                _cycle = (ushort)(Merge(_cycle) & 4095);
                _nextTick = time + Period * 7;
                break;
            case 4:
            case 6:
            case 8:
                int latch = ((offset & 14) - 4) / 2;
                _writeLatch[latch] = (ushort)(Merge(_writeLatch[latch]) & 4095);
                if ((mask & 0xff) == 0) break;
                if (latch != 1) Push(0, _writeLatch[latch]);
                if (latch != 0) Push(1, _writeLatch[latch]);
                break;
        }
    }
}
