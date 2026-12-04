namespace RetroMediaLab.Chips.Audio.Sega.PWM32X;

public sealed partial class Pwm32X
{
    public ushort Read(int offset, uint tick)
    {
        Update(tick);
        int Status(int channel) => (_count[channel] == 0 ? 0x4000 : 0) | (_count[channel] == 3 ? 0x8000 : 0);
        return (offset & 14) switch
        {
            0 => _control, 2 => _cycle, 4 => (ushort)Status(0), 6 => (ushort)Status(1),
            8 => (ushort)((_count[0] == 0 && _count[1] == 0 ? 0x4000 : 0) | (_count[0] == 3 || _count[1] == 3 ? 0x8000 : 0)), _ => 0
        };
    }
    public void Write(int offset, ushort value, uint tick)
    {
        Update(tick);
        switch (offset & 14)
        {
            case 0:
                _control = (ushort)(value & 0xf9f);
                if ((_control & 15) == 0) PublishOutput(tick, 0, 0);
                if ((_control & 0x80) == 0) { _dmaRequest = false; InterruptChanged?.Invoke(); }
                break;
            case 2: _cycle = (ushort)(value & 4095); _nextTick = (long)tick * 3 + Period * 7; break;
            case 4: Push(0, value); break; case 6: Push(1, value); break; case 8: Push(0, value); Push(1, value); break;
        }
    }
}
