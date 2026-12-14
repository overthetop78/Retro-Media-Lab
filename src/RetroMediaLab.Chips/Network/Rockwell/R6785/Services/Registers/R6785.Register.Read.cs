using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    public byte ReadRegister(int register)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(register);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(register, RegisterCount);
        switch (_state)
        {
            case R6785OperatingState.Normal:
                RefreshNormalStatus();
                byte data = Registers.Data[register];
                if (register == 0)
                {
                    if (RxFifo.Count != 0)
                    {
                        RxFifo.Dequeue();
                        UpdateRxFifoStatus();
                        UpdateInterrupt();
                    }
                }
                else if (register == 0x16)
                {
                    if (_v8bisEnabled)
                    {
                        if (_connectState == R6785ConnectionState.Connected)
                            data = 0;
                        else
                            data = _bus.DetectTone();
                        Registers.SECRXB = data;
                    }

                    if (DiagnosticsEnabled)
                        Debug.WriteLine($"{ReadRegisterMessage26}{data:x}");
                }
                else if (register == 0x17)
                    if (DiagnosticsEnabled)
                        Debug.WriteLine($"{ReadRegisterMessage27}{data:x}");
                return data;
            case R6785OperatingState.ControllerTest:
            case R6785OperatingState.DspTest:
            case R6785OperatingState.EndDsp:
                if (register == 0x10)
                    return 0;
                return Registers.Data[register];
            case R6785OperatingState.Resetting:
                return 0;
            default:
                return 0;
        }
    }

    public void RefreshStatus()
    {
        if (_state != R6785OperatingState.Normal)
            return;
        RefreshNormalStatus();
    }

    private void RefreshNormalStatus()
    {
        if (!_statusDirty)
            return;
        _statusDirty = false;
        SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.CTSShift, Registers.RTS != 0 && _connectState == R6785ConnectionState.Connected);
        SetStatusBit(R6785Registers.ToneStatusRegister, R6785Registers.TONEAShift, _connectState is R6785ConnectionState.Disconnected or R6785ConnectionState.NegotiationComplete);
        SetStatusBit(R6785Registers.ToneStatusRegister, R6785Registers.TONEBShift, _connectState is R6785ConnectionState.Disconnected or R6785ConnectionState.NegotiationComplete);
        SetStatusBit(R6785Registers.ToneStatusRegister, R6785Registers.TONECShift, _connectState is R6785ConnectionState.Disconnected or R6785ConnectionState.NegotiationComplete);
        if (Registers.FIFOEN != 0 || _moduleDownload)
        {
            SetStatusBit(R6785Registers.FifoStatusRegister, R6785Registers.TXFNFShift, _txFifoSize <= 15f);
            SetStatusBit(R6785Registers.ReceiveStatusRegister, R6785Registers.TXHFShift, _txFifoSize >= 8f);
        }
        else
        {
            SetStatusBit(R6785Registers.FifoStatusRegister, R6785Registers.TXFNFShift, _txFifoSize == 0f);
            SetStatusBit(R6785Registers.ReceiveStatusRegister, R6785Registers.TXHFShift, _txFifoSize >= 1f);
        }
    }
}
