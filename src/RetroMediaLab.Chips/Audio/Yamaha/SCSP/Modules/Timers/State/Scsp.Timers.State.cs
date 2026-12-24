namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly Timer[] _timers = new Timer[TimerCount];
    private uint _timerSampleCounter;

    private struct Timer
    {
        public int Control;
        public byte Counter;
        public int Reload;
    }

}
