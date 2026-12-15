using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private const uint DspLoopMask = 0xfff;
    private const uint DspDataAddressMask = 0x3f;
    private const uint DspClockDivider = 2;
    private const int MaxBreakpoints = 10;
}
