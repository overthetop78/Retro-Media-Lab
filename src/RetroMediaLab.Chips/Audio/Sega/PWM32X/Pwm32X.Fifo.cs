namespace RetroMediaLab.Chips.Audio.Sega.PWM32X;

public sealed partial class Pwm32X
{
    private void Push(int channel, ushort value)
    {
        if (_count[channel] == 3)
        {
            _head[channel] = (_head[channel] + 1) % 3;
            _count[channel]--;
        }
        _fifo[channel * 3 + (_head[channel] + _count[channel]) % 3] = (ushort)((value - 1) & 4095); _count[channel]++;
    }
}
