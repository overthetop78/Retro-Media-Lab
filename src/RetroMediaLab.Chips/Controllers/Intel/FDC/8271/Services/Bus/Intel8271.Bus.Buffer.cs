using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private bool _commandPending;
    private bool _parameterPending;
    private byte _bufferedCommand;
    private byte _bufferedParameter;
    private long _registerClockFraction;

    private void BufferBusWrite(int register, byte value)
    {
        if (_resetAsserted && register != 2) return;
        switch (register)
        {
            case 0:
                if ((_status & Intel8271Constants.Busy) != 0) return; // Une commande pendant Busy est illégale selon Intel.
                if (!_parameterPending) _registerClockFraction = 0;
                _bufferedCommand = value;
                _commandPending = true;
                SetStatus(Intel8271Constants.Busy);
                break;
            case 1:
                if (!_commandPending && !_parameterPending) _registerClockFraction = 0;
                _bufferedParameter = value; // Intel : écrire avec Parameter Full écrase le paramètre précédent.
                _parameterPending = true;
                break;
            default:
                Write(register, value);
                break;
        }
        PublishClockEvent();
    }

    private void TickBusBuffers()
    {
        if (_ownerClockRatio == 1 &&
            _chipClockRatio == 1)
        {
            if (_commandPending)
            {
                _commandPending = false;
                AcceptCommand(_bufferedCommand);
            }
            else if (_parameterPending)
            {
                _parameterPending = false;
                Write(1, _bufferedParameter);
            }

            return;
        }

        _registerClockFraction += _chipClockRatio;

        while (_registerClockFraction >= _ownerClockRatio &&
               (_commandPending || _parameterPending))
        {
            _registerClockFraction -= _ownerClockRatio;

            if (_commandPending)
            {
                _commandPending = false;
                AcceptCommand(_bufferedCommand);
            }
            else
            {
                _parameterPending = false;
                Write(1, _bufferedParameter);
            }
        }
    }
}
