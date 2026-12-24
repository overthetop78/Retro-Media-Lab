namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly byte[] _midiInput = new byte[MidiFifoCapacity];
    private readonly byte[] _midiOutput = new byte[MidiFifoCapacity];
    private int _midiInputCount;
    private int _midiOutputCount;
    private int _midiFlags;
}
