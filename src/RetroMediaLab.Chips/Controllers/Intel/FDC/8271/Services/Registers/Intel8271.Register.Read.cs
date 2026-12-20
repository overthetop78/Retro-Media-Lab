using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    public byte Read(int register)
    {
        switch ((register & 4) != 0
            ? 4
            : register & Intel8271Constants.RegisterMask)
        {
            case 0:
                return (byte)(
                    _status |
                    (_commandPending ? Intel8271Constants.CommandFull : 0) |
                    (_parameterPending ? Intel8271Constants.ParameterFull : 0));

            case 1:
            {
                byte result = _result;

                if ((_status & Intel8271Constants.ResultFull) != 0)
                {
                    SetStatus((byte)(
                        _status &
                        ~(Intel8271Constants.ResultFull | Intel8271Constants.Interrupt)));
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
