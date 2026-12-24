namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int MidiFifoCapacity = 4;
    private const byte MidiEmptyData = byte.MaxValue;
    private const int MidiInputInterrupt = 0x008;
    private const int MidiOutputInterrupt = 0x200;
    private const int MidiStatusShift = sizeof(byte) * 8;
    private const int MidiInputEmpty = 0x01;
    private const int MidiInputFull = 0x02;
    private const int MidiInputOverflow = 0x04;
    private const int MidiOutputEmpty = 0x08;
    private const int MidiOutputFull = 0x10;

}
