namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static class MapleFrameConstants
{
    internal const int WordAlignmentMask = sizeof(uint) - 1;
    internal const uint ByteMask = byte.MaxValue;
    internal const int SenderShift = 8;
    internal const int RecipientShift = 16;
    internal const int SizeShift = 24;
    internal const uint MainPortBit = 0x20;
    internal const byte StringPadding = (byte)' ';
}
