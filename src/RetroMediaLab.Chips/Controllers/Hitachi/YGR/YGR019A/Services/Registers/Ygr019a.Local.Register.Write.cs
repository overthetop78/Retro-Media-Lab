using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public void LocalWriteWord(uint offset, ushort value)
    {
        switch (offset)
        {
            case LocalFifo:
                WriteFifo(value);
                return;

            case LocalTransferControl:
                if ((value & FifoResetMask) != 0)
                    ResetFifo();

                _transferControl = value;
                return;

            case LocalMailboxStatus:
                _mailboxStatus = value;
                return;

            case LocalCdIrqFlags:
                _cdIrqFlags = value;
                return;

            case LocalRegister08:
                _register08 = (ushort)(value & Register08WriteMask);
                return;

            case LocalHirqMask:
                _hirqMask = (ushort)(value & LocalHirqMaskWriteMask);
                return;

            case LocalRegister0C:
                Register0C = value;
                return;

            case LocalMailbox1:
                _responseRegister1 = value;
                return;

            case LocalMailbox2:
                _responseRegister2 = value;
                return;

            case LocalMailbox3:
                _responseRegister3 = value;
                return;

            case LocalMailbox4:
                _responseRegister4 = value;
                return;

            case LocalHirqSet:
                _hirq |= value;
                return;

            case LocalRegister1A:
                _register1A = value;
                return;
        }

        Debug.Assert(false);
    }
}
