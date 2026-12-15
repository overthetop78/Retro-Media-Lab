using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public ushort LocalReadWord(uint offset)
    {
        switch (offset)
        {
            case LocalFifo:
                return ReadFifo();

            case LocalTransferControl:
                return _transferControl;

            case LocalMailboxStatus:
                return _mailboxStatus;

            case LocalCdIrqFlags:
                return _cdIrqFlags;

            case LocalRegister08:
                return _register08;

            case LocalHirqMask:
                return _hirqMask;

            case LocalMailbox1:
                return _commandRegister1;

            case LocalMailbox2:
                return _commandRegister2;

            case LocalMailbox3:
                return _commandRegister3;

            case LocalMailbox4:
                return _commandRegister4;

            case LocalRegister1A:
                return _register1A;

            case LocalRegister1C:
                return _register1C;
        }

        Debug.Assert(false);
        return 0;
    }
}
