namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public const int ContextSize = 28;
    private const int CyclesOffset = 0;
    private const int CyclesPerLineOffset = 4;
    private const int DotMaskOffset = 8;
    private const int StampShiftOffset = 12;
    private const int MapShiftOffset = 13;
    private const int BufferOffsetOffset = 14;
    private const int BufferStartOffset = 16;
    private const int TracePointerOffset = 20;
    private const int MapPointerOffset = 24;
    private const uint TracePointerMask = 0x3fff8;
    private const uint MapPointerMask = 0x3ffff;
}
