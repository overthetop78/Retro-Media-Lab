namespace RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Constants;

internal static class Ppi8255Constants
{
    internal const int PortA = 0;
    internal const int PortB = 1;
    internal const int PortC = 2;
    internal const int Control = 3;
    internal const int RegisterMask = 3;
    internal const byte ModeSet = 0x80;
    internal const byte GroupAModeMask = 0x60;
    internal const byte GroupAModeOne = 0x20;
    internal const byte GroupAModeTwo = 0x40;
    internal const byte GroupBModeOne = 0x04;
    internal const byte InputA = 0x10;
    internal const byte InputB = 0x02;
    internal const byte InputUpperC = 0x08;
    internal const byte InputLowerC = 0x01;
    internal const byte UpperC = 0xf0;
    internal const byte LowerC = 0x0f;
    internal const byte ResetControl = 0x9b;
    internal const int BitSelectionShift = 1;
    internal const int BitSelectionMask = 7;
    internal const int BitSet = 1;
    internal const byte InterruptA = 0x08;
    internal const byte InputStrobeA = 0x10;
    internal const byte InputBufferA = 0x20;
    internal const byte OutputAcknowledgeA = 0x40;
    internal const byte OutputBufferA = 0x80;
    internal const byte InterruptB = 0x01;
    internal const byte BufferB = 0x02;
    internal const byte HandshakeB = 0x04;
    internal const byte ObserveA = 0x01;
    internal const byte ObserveB = 0x02;
    internal const byte ObserveC = 0x04;
    internal const byte ObserveAll = ObserveA | ObserveB | ObserveC;
}
