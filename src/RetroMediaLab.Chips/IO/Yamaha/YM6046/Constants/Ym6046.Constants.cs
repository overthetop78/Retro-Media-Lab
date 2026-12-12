namespace RetroMediaLab.Chips.IO.Yamaha.YM6046;

public sealed partial class Ym6046
{
    public const int ContextSize = 16;
    private const int PortCount = 3;
    private const uint FirstDataRegister = 1;
    private const uint LastDataRegister = 3;
    private const uint FirstControlRegister = 4;
    private const uint LastControlRegister = 6;
    private const uint ControlRegisterOffset = 3;
    private const uint OutputOnlyBit = 0x80;
    private const byte SerialControlMask = 0xf8;
    private const byte UnconnectedPort = 0x7f;
    private const int TransmitA = 7, TransmitB = 10, TransmitExtension = 13;
    private const int SerialControlA = 9, SerialControlB = 12, SerialControlExtension = 15;
    private const byte ResetTransmit = 0xff;
    private const byte ResetExtensionTransmit = 0xfb;
    private const string ComponentName = "YM6046";
}
