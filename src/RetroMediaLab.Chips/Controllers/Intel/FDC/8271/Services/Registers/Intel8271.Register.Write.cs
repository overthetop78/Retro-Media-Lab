using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    public void Write(int register, byte value)
    {
        WriteRegister(register, value);
        PublishClockEvent();
    }

    private void WriteRegister(int register, byte value)
    {
        register = (register & 4) != 0
            ? 4
            : register & C.RegisterMask;

        if (_resetAsserted && register != 2)
            return;

        switch (register)
        {
            case 0:
                Command(value);
                break;

            case 1:
                if ((_status & C.Busy) == 0 ||
                    _parameterCount >= _requiredParameters)
                    return;

                _parameters[_parameterCount++] = value;

                if (_parameterCount == _requiredParameters)
                    BeginCommand();

                break;

            case 2:
                SetReset((value & 1) != 0);
                break;

            case 4:
            {
                if (!_awaitingData)
                {
                    _data = value;
                    break;
                }

                // Ne pas détruire un octet de lecture
                // attendant son acquittement.
                if (!CanWriteTransfer)
                    break;

                byte diskValue = _data;
                _data = value;

                if (_phase == Phase.Scan)
                    CompareScanByte(diskValue, value);
                else
                    CaptureSerialWrite(value);

                AcknowledgeData();
                break;
            }
        }
    }
}
