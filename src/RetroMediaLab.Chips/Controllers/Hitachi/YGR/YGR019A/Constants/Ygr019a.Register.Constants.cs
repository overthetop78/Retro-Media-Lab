namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    private const uint HostFifo = 0x00;
    private const uint HostFifoMirror = 0x02;

    private const uint HostHirq = 0x08;
    private const uint HostHirqMirror = 0x0A;
    private const uint HostHirqMask = 0x0C;
    private const uint HostHirqMaskMirror = 0x0E;

    private const uint HostMailbox1 = 0x18;
    private const uint HostMailbox1Mirror = 0x1A;
    private const uint HostMailbox2 = 0x1C;
    private const uint HostMailbox2Mirror = 0x1E;
    private const uint HostMailbox3 = 0x20;
    private const uint HostMailbox3Mirror = 0x22;
    private const uint HostMailbox4 = 0x24;
    private const uint HostMailbox4Mirror = 0x26;

    private const uint HostMpegRgb = 0x28;
    private const uint HostMpegRgbMirror = 0x2A;

    private const uint LocalFifo = 0x00;
    private const uint LocalTransferControl = 0x02;
    private const uint LocalCdIrqLow = 0x04;
    private const uint LocalCdIrqHigh = 0x06;
    private const uint LocalCdMaskLow = 0x08;
    private const uint LocalCdMaskHigh = 0x0A;
    private const uint LocalRegister0C = 0x0C;
    private const uint LocalRegister0E = 0x0E;

    private const uint LocalMailbox1 = 0x10;
    private const uint LocalMailbox2 = 0x12;
    private const uint LocalMailbox3 = 0x14;
    private const uint LocalMailbox4 = 0x16;

    private const uint LocalRegister18 = 0x18;
    private const uint LocalRegister1A = 0x1A;
    private const uint LocalRegister1C = 0x1C;
    private const uint LocalHirqSet = 0x1E;

    private const ushort TransferControlWriteMask = 0x000F;
    private const ushort CdIrqLowWriteMask = 0x0003;
    private const ushort CdMaskLowWriteMask = 0x0003;
    private const ushort CdMaskHighWriteMask = 0x0070;

    private const ushort Register0CWriteMask = 0x0003;
    private const ushort Register18WriteMask = 0x003F;
    private const ushort Register1AWriteMask = 0x00D7;
    private const ushort Register1CWriteMask = 0x00FF;

    private const ushort HirqValidMask = 0x3FFF;

    private const ushort MailboxCommandWrittenFlag = 0x0001;
    private const ushort MailboxResponseReadFlag = 0x0002;
}
