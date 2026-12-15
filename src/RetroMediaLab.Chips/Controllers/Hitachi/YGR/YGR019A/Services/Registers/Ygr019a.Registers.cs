namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    private ushort _transferControl;
    private ushort _cdIrqFlags;
    private ushort _mailboxStatus;
    private ushort _register08;

    private ushort _hirq;
    private ushort _hirqMask;

    private ushort _commandRegister1;
    private ushort _commandRegister2;
    private ushort _commandRegister3;
    private ushort _commandRegister4;

    private ushort _responseRegister1;
    private ushort _responseRegister2;
    private ushort _responseRegister3;
    private ushort _responseRegister4;

    private ushort _mpegRgb;
    private ushort _register1A;
    private ushort _register1C = 0;

    public ushort Register0C { get; private set; }
}
