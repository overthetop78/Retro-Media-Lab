namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class Aica
{
    internal const uint MidiInputRegisterAddress = 0x2808;
    internal const uint MidiStatusRegisterAddress = MidiInputRegisterAddress + 1;
    internal const int MidiInputFifoCapacity = 4;
}
