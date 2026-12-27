namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private static class Yx5200UartConstants
    {
        internal const byte UsbTrackFinishedResponse = 0x3c;
        internal const byte SdTrackFinishedResponse = 0x3d;
        internal const byte FlashTrackFinishedResponse = 0x3e;
        internal const byte ErrorResponse = 0x40;
        internal const byte AcknowledgementResponse = 0x41;
        internal const int DefaultTransmitBufferLimit = 4096;
        internal const int FrameLength = 10;
        internal const int ShortFrameLength = 8;
        internal const int BaudRate = 9600;
        internal const byte StartMarker = 0x7e;
        internal const byte Version = 0xff;
        internal const byte PayloadLength = 6;
        internal const byte EndMarker = 0xef;
        internal const int VersionOffset = 1;
        internal const int PayloadLengthOffset = 2;
        internal const int FeedbackOffset = 4;
        internal const int ChecksumOffset = 7;
        internal const byte IdleCycle = 0;
        internal const byte FirstDataCycle = 1;
        internal const int StopCycle = 9;
        internal const int CommandOffset = 3;
        internal const int ParameterHighOffset = 5;
        internal const int ParameterLowOffset = 6;
        internal const int HighByteShift = 8;
    }
}
