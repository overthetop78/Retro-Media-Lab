namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    private readonly ushort[] _fifo = new ushort[FifoSize];

    private int _fifoReadPointer;
    private int _fifoWritePointer;
    private int _fifoCount;
}
