using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public ushort LocalReadWord(uint offset)
    {
        switch (offset)
        {
            case LocalFifo:
                if ((_transferControl &
                    (TransferDirectionMask | TransferEnableMask))
                    == TransferDirectionMask &&
                    _fifoCount == 1)
                {
                    _transferControl |= TransferEnableMask;
                }

                return ReadFifo();

            case LocalTransferControl:
                return _transferControl;

            case LocalCdIrqLow:
                return _cdIrqLow;

            case LocalCdIrqHigh:
                return _cdIrqHigh;

            case LocalCdMaskLow:
                return _cdMaskLow;

            case LocalCdMaskHigh:
                return _cdMaskHigh;

            case LocalRegister0C:
                return Register0C;

            case LocalRegister0E:
                return _register0E;

            case LocalMailbox1:
                return _commandRegister1;

            case LocalMailbox2:
                return _commandRegister2;

            case LocalMailbox3:
                return _commandRegister3;

            case LocalMailbox4:
                return _commandRegister4;

            case LocalRegister18:
                return _register18;

            case LocalRegister1A:
                return _register1A;

            case LocalRegister1C:
                return _register1C;

            case LocalHirqSet:
                return _hirq;
        }

        Debug.Assert(false);
        return 0;
    }
}
