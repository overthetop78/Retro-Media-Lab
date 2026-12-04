namespace RetroMediaLab.Chips.Audio.Sega.PWM32X;

public sealed partial class Pwm32X
{
    public void Acknowledge() { InterruptPending = false; InterruptChanged?.Invoke(); }
}
