namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4BusStateController
{
    private const int RegisterCount = 19;
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const uint Bcr1 = 0x00, Bcr2 = 0x04, Wcr1 = 0x08, Wcr2 = 0x0c;
    private const uint Wcr3 = 0x10, Mcr = 0x14, Pcr = 0x18, Rtcsr = 0x1c;
    private const uint Rtcnt = 0x20, Rtcor = 0x24, Rfcr = 0x28, Pctra = 0x2c;
    private const uint Pdtra = 0x30, Pctrb = 0x40, Pdtrb = 0x44, Gpioic = 0x48;
    private const uint Bcr1Mask = 0x033efffd, Bcr2Mask = 0x3ffd;
    private const uint Wcr1Mask = 0x77777777, Wcr2Mask = 0xfffeefff;
    private const uint Wcr3Mask = 0x07777777, McrMask = 0xf8bbffff;
    private const uint PortBDataMask = 0x000f;
    private const uint Bcr2Reset = 0x3ffc, RefreshReset = 17;
    private const uint PortLowMask = 0x0f;
    private const uint PortAlwaysHigh = 0x08, PortHighUnlessData = 0x0b, PortHighIfData = 0x0c;
    private const uint PortSelectedData = 2;
    private const ushort PortHighResult = 3;
    private const int CableShift = 8;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
}
