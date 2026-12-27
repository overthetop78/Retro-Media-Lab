namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants;

internal static partial class Hd63463Constants
{
    public const int BufferCount = 2;

    public const int BufferBytes = 256;

    public const int BufferParameterLength = 2;

    public const ushort BufferSelect = 0x8000;

    public const ushort BufferOffsetMask = 0x00ff;

    public const ushort BufferReservedMask = 0x7f00;

    public const int OpenBufferCycles = 100;

    public const int BufferDmaCycles = 150;
    public const ushort BufferPointerAlignmentMask = sizeof(ushort) - 1;
}
