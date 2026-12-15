using RetroMediaLab.Chips.Controllers.Hitachi.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;


public sealed partial class Ygr(
    Func<uint, ushort> readMpegWord,
    Action<uint, ushort> writeMpegWord,
    Func<ushort> readSh1InterruptPriorityB,
    Action<int, int> sendSh1Interrupt)
{
    private readonly ushort[] _fifo = new ushort[FifoSize];
    private int _fifoReadPointer;
    private int _fifoWritePointer;
    private int _fifoCount;
    private ushort _transferControl;
    private ushort _cdIrqFlags;
    private ushort _mailboxStatus;
    private ushort _unknown;
    private ushort _hirq;
    private ushort _hirqMask;
    private ushort _cr1;
    private ushort _cr2;
    private ushort _cr3;
    private ushort _cr4;
    private ushort _rr1;
    private ushort _rr2;
    private ushort _rr3;
    private ushort _rr4;
    private ushort _mpegRgb;
    private ushort _register1A;
    private ushort _register1C = 0;

    internal ushort Register0C { get; private set; }
}
