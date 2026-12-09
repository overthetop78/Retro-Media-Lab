using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    public byte Read(int register)
    {
        switch ((register & 4) != 0
            ? 4
            : register & C.RegisterMask)
        {
            case 0:
                return (byte)(
                    _status |
                    (_commandPending ? C.CommandFull : 0) |
                    (_parameterPending ? C.ParameterFull : 0));

            case 1:
            {
                byte result = _result;

                if ((_status & C.ResultFull) != 0)
                {
                    SetStatus((byte)(
                        _status &
                        ~(C.ResultFull | C.Interrupt)));
                }

                return result;
            }

            case 4:
            {
                byte data = _data;

                if (CanReadTransfer)
                {
                    _readBytes[_drive]++;
                    AcknowledgeData();
                }

                return data;
            }

            default:
                return 0;
        }
    }
}
