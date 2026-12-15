
namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public void HostWriteWord(uint offset, ushort value)
    {
        switch (offset)
        {
            case HostFifo:
                if ((_transferControl & TransferDirectionMask) != 0)
                    WriteFifo(value);

                return;

            case HostHirq:
            case HostHirqMirror:
                _hirq &= value;
                UpdateHostInterrupt();
                return;

            case HostHirqMask:
            case HostHirqMaskMirror:
                _hirqMask = value;
                UpdateHostInterrupt();
                return;

            case HostMailbox1:
            case HostMailbox1Mirror:
                _commandRegister1 = value;
                return;

            case HostMailbox2:
            case HostMailbox2Mirror:
                _commandRegister2 = value;
                return;

            case HostMailbox3:
            case HostMailbox3Mirror:
                _commandRegister3 = value;
                return;

            case HostMailbox4:
            case HostMailbox4Mirror:
                _commandRegister4 = value;
                _cdIrqLow |= MailboxCommandWrittenFlag;
                requestCommandInterrupt();
                return;

            case HostMpegRgb:
            case HostMpegRgbMirror:
                _mpegRgb = value;
                return;
        }
    }

    public void HostWriteLong(uint offset, uint value)
    {
        switch (offset)
        {
            case HostFifo:
                if ((_transferControl & TransferDirectionMask) != 0)
                {
                    WriteFifo((ushort)(value >> WordBitCount));
                    WriteFifo(unchecked((ushort)value));
                }

                return;

            case HostHirqMask:
                _hirqMask = unchecked((ushort)value);
                UpdateHostInterrupt();
                return;
        }
    }
}
