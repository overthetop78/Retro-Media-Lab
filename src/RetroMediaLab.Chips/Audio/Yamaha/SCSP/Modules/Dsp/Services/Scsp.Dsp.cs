namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp : IDisposable
    {
        public Dsp(Memory<byte> soundRam)
        {
            _soundRam = soundRam;
        }
    }
}
