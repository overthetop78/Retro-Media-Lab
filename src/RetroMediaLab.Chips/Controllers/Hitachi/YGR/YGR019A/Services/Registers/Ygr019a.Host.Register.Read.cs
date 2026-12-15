using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ushort HostReadWord(uint offset)
    {
        switch (offset)
        {
            case HostFifo:
            case HostFifoMirror:
                return ReadFifo();

            case HostHirq:
            case HostHirqMirror:
                return _hirq;

            case HostHirqMask:
            case HostHirqMaskMirror:
                return _hirqMask;

            case HostMailbox1:
            case HostMailbox1Mirror:
                return _responseRegister1;

            case HostMailbox2:
            case HostMailbox2Mirror:
                return _responseRegister2;

            case HostMailbox3:
            case HostMailbox3Mirror:
                return _responseRegister3;

            case HostMailbox4:
            case HostMailbox4Mirror:
                _cdIrqLow |= MailboxResponseReadFlag;
                return _responseRegister4;

            case HostMpegRgb:
            case HostMpegRgbMirror:
                return _mpegRgb;
        }

        Debug.Assert(false);
        return 0;
    }

    public uint HostReadLong(uint offset)
    {
        switch (offset)
        {
            case HostFifo:
            {
                uint value = ReadFifo();
                value <<= WordBitCount;
                value |= ReadFifo();
                return value;
            }

            case HostHirq:
                return ((uint)_hirq << WordBitCount) | _hirq;

            case HostHirqMask:
                return ((uint)_hirqMask << WordBitCount) | _hirqMask;

            case HostMailbox1:
                return ((uint)_responseRegister1 << WordBitCount)
                    | _responseRegister1;

            case HostMailbox2:
                return ((uint)_responseRegister2 << WordBitCount)
                    | _responseRegister2;

            case HostMailbox3:
                return ((uint)_responseRegister3 << WordBitCount)
                    | _responseRegister3;

            case HostMailbox4:
                _cdIrqLow |= MailboxResponseReadFlag;

                return ((uint)_responseRegister4 << WordBitCount)
                    | _responseRegister4;

            case HostMpegRgb:
                return ((uint)_mpegRgb << WordBitCount) | _mpegRgb;
        }

        return 0;
    }
}
