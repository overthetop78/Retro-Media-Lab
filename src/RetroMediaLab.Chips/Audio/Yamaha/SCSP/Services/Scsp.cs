namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp : IDisposable
{
    public ScspEngine Engine { get; }
    public bool UseDspDynarec { get => _dsp.UseDynarec; set => _dsp.UseDynarec = value; }
}
