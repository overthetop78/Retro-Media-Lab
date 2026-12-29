namespace RetroMediaLab.Chips.Video.Mitsubishi.M58741P.Constants;

internal static class M58741PConstants
{
    internal const int Width = 64, LogicalHeight = 64, ScanlineRepeat = 3;
    internal const int Height = LogicalHeight * ScanlineRepeat, BytesPerPixel = 4;
    internal const int ColumnMask = 0x3f, UnusedAddressMask = 0xc0;
    internal const uint Background = 0xff000000, Foreground = 0xff00ff80;
}
