namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int TimerCount = 3;
    private const int TimerReloadUnset = -1;
    private const int TimerAInterrupt = 0x40;
    private const int TimerBInterrupt = 0x80;
    private const int TimerCInterrupt = 0x100;
    private const int SampleInterrupt = 0x400;
}
