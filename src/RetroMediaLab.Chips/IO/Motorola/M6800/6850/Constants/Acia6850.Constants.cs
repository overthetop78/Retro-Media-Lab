namespace RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Constants;

internal static class Acia6850Constants
{
    internal const int StateFormatVersion = 1;
    internal const byte ReceiveDataFull = 0x01;
    internal const byte TransmitDataEmpty = 0x02;
    internal const byte CarrierAbsent = 0x04;
    internal const byte ClearToSendBlocked = 0x08;
    internal const byte FramingError = 0x10;
    internal const byte Overrun = 0x20;
    internal const byte ParityError = 0x40;
    internal const byte InterruptRequest = 0x80;
    internal const byte ReceiveErrors = FramingError | ParityError;
    internal const int DividerMask = 3;
    internal const int MasterResetSelection = 3;
    internal const int WordFormatShift = 2;
    internal const int WordFormatMask = 7;
    internal const int TransmitControlShift = 5;
    internal const int TransmitControlMask = 3;
    internal const byte ReceiveInterruptEnable = 0x80;
    internal const int DirectClockDivider = 1;
    internal const int ClockDivider16 = 16;
    internal const int ClockDivider64 = 64;
    internal const int ResetClockDivider = 0;
    internal const int SevenDataBits = 7;
    internal const int EightDataBits = 8;
    internal const int FirstEightBitFormat = 4;
    internal const int OneStopBit = 1;
    internal const int TwoStopBits = 2;
    internal const int HalfBitDivisor = 2;
    internal const int IdleReceiveStep = -1;
    internal const int FollowProgrammedBaudRate = 0;
    internal const int LeastSignificantBit = 1;
}
