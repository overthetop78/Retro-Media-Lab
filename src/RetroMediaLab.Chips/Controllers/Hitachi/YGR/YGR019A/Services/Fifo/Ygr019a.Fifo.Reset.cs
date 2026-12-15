namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    private void ResetFifo()
    {
        _fifoReadPointer = 0;
        _fifoWritePointer = 0;
        _fifoCount = 0;
    }
}
