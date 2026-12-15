namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public void Reset()
    {
        _transferControl = 0;

        _cdIrqLow = 0;
        _cdIrqHigh = 0;
        _cdMaskLow = 0;
        _cdMaskHigh = 0;

        _hirq = 0;
        _hirqMask = 0;

        _commandRegister1 = 0;
        _commandRegister2 = 0;
        _commandRegister3 = 0;
        _commandRegister4 = 0;

        _responseRegister1 = 0;
        _responseRegister2 = 0;
        _responseRegister3 = 0;
        _responseRegister4 = 0;

        _mpegRgb = 0;

        Register0C = 0;
        _register0E = 0;
        _register18 = 0;
        _register1A = 0;
        _register1C = 0;

        Array.Clear(_fifo);

        ResetFifo();

        setHostInterruptLine(false);
    }
}
