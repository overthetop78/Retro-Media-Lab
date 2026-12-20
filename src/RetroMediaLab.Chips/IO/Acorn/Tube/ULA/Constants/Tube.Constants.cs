namespace RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants;

internal static class TubeConstants
{
    public const int StateVersion = 1;
    public const int Channels = 4;
    public const int RegisterMask = 7;
    public const int ChannelOneCapacity = 24;
    public const int LatchCapacity = 1;
    public const int SingleByteTransfer = 1;
    public const int TwoByteTransfer = 2;
    public const int DataRegisterMask = 1;
    public const int ChannelThree = 2;
    public const int ChannelThreeCapacity = 2;
    public const int ChannelFour = 3;
    public const byte Available = 0x80;
    public const byte Space = 0x40;
    public const byte HostInterrupt = 0x01;
    public const byte ParasiteInterruptOne = 0x02;
    public const byte ParasiteInterruptFour = 0x04;
    public const byte ParasiteNmi = 0x08;
    public const byte TwoByteTransfers = 0x10;
    public const byte ParasiteReset = 0x20;
    public const byte ResetRegisters = 0x40;
    public const byte SetFlags = 0x80;
    public const byte ControlMask = 0x3f;
    public const byte WritableControlMask = ControlMask | ResetRegisters;
    public const int DmaDataRegister = 5;
}
