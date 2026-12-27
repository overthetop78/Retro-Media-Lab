
namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    public void Write(uint data)
    {
        data = data != 0 ? 1u : 0u;
        if (_rxCycle == Yx5200UartConstants.IdleCycle)
        {
            if (data == 0)
            {
                _rxBuffer[_rxCounter] = 0;
                _rxCycle = Yx5200UartConstants.FirstDataCycle;
            }
        }
        else if (_rxCycle < Yx5200UartConstants.StopCycle)
        {
            _rxBuffer[_rxCounter] |= unchecked((byte)(data << (_rxCycle - 1)));
            _rxCycle++;
        }
        else
        {
            try
            {
                if (data != 0)
                {
                    ReceiveByteCompleted();
                }
                else
                {
                    _rxCounter = 0;
                    QueueResponse(Yx5200UartConstants.ErrorResponse, (ushort)Yx5200Error.InvalidSerialFrame);
                }
            }
            finally { _rxCycle = Yx5200UartConstants.IdleCycle; }
        }
    }
}
