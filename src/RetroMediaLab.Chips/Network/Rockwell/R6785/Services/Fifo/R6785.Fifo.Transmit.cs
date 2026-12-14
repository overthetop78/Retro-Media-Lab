using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private void Transmit(uint data)
    {
        if (_v8bisEnabled && Registers.RTS == 0)
            _bus.EmitTone(unchecked((byte)data));
        else if (_moduleDownload)
            _downloadCrc = unchecked((byte)((_downloadCrc << 1) + ((_downloadCrc & 0x80) >> 7) + (data & 0xff)));
        else if (_connectState is R6785ConnectionState.Disconnected or R6785ConnectionState.Dialing)
        {
            if (_connectState == R6785ConnectionState.Disconnected)
            {
                Trace.TraceInformation(TransmitMessage25);
                _statusDirty = true;
                _connectState = R6785ConnectionState.Dialing;
                Registers.SECRXB = 0;
            }

            ScheduleCallback(DialPollDelayMilliseconds);
        }
        else if (_connectState == R6785ConnectionState.Connected && Registers.RTS != 0)
        {
            _bus.Write(unchecked((byte)data));
            Registers.TDBE = 0;
            _statusDirty = true;
            _txFifoSize += 1f;
            if (Registers.FIFOEN != 0)
            {
                SetStatusBit(R6785Registers.FifoStatusRegister, R6785Registers.TXFNFShift, _txFifoSize <= 15f);
                SetStatusBit(R6785Registers.ReceiveStatusRegister, R6785Registers.TXHFShift, _txFifoSize >= 8f);
            }
            else
            {
                SetStatusBit(R6785Registers.FifoStatusRegister, R6785Registers.TXFNFShift, false);
                SetStatusBit(R6785Registers.ReceiveStatusRegister, R6785Registers.TXHFShift, true);
            }
        }
    }
}
