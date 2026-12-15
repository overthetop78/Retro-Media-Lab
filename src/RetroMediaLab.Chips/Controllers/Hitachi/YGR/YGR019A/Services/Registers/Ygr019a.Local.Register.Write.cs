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

                if ((_transferControl &
                    (TransferDirectionMask | TransferEnableMask))
                    == (TransferDirectionMask | TransferEnableMask))
                {
                    _transferControl &=
                        unchecked((ushort)~TransferEnableMask);
                }

                return;

            case LocalTransferControl:
                _transferControl =
                    (ushort)(value & TransferControlWriteMask);

                if ((_transferControl & FifoResetMask) != 0)
                    ResetFifo();

                return;

            case LocalCdIrqLow:
                _cdIrqLow =
                    (ushort)(value & CdIrqLowWriteMask);

                return;

            case LocalCdIrqHigh:
                _cdIrqHigh &= value;
                return;

            case LocalCdMaskLow:
                _cdMaskLow =
                    (ushort)(value & CdMaskLowWriteMask);

                return;

            case LocalCdMaskHigh:
                _cdMaskHigh =
                    (ushort)(value & CdMaskHighWriteMask);

                return;

            case LocalRegister0C:
                Register0C =
                    (ushort)(value & Register0CWriteMask);

                return;

            case LocalRegister0E:
                _register0E = value;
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

            case LocalRegister18:
                _register18 =
                    (ushort)(value & Register18WriteMask);

                return;

            case LocalRegister1A:
                _register1A =
                    (ushort)(value & Register1AWriteMask);

                return;

            case LocalRegister1C:
                _register1C =
                    (ushort)(value & Register1CWriteMask);

                return;

            case LocalHirqSet:
                _hirq |= (ushort)(value & HirqValidMask);
                UpdateHostInterrupt();
                return;
        }

        Debug.Assert(false);
    }
}
