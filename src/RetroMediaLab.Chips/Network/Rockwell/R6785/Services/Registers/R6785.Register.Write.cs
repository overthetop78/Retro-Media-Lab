using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private void NormalWrite(int register, uint data)
    {
        uint old = Registers.Data[register];
        uint mask = R6785Registers.WriteMask[register];
        Registers.Data[register] = (byte)((old & ~mask) | (data & mask));
        switch (register)
        {
            case R6785Registers.TransmitControlRegister:
                Registers.RTSDT = (byte)(Registers.RTSDE != 0 && _connectState == R6785ConnectionState.Connected ? 1 : 0);
                if (DiagnosticsEnabled)
                    Debug.WriteLine($"{NormalWriteMessage28}{Registers.Data[register]:x}");
                break;
            case R6785Registers.FramingControlRegister:
                if (DiagnosticsEnabled)
                    Debug.WriteLine($"{NormalWriteMessage29}{Registers.PEN}");
                if (Registers.PEN != 0)
                    Trace.TraceWarning(NormalWriteMessage30);
                if (Registers.HDLC != 0)
                    Trace.TraceWarning(NormalWriteMessage31);
                break;
            case R6785Registers.ProtocolControlRegister:
                if (((old ^ data) & R6785Registers.RTSMask) != 0)
                    _statusDirty = true;
                if (DiagnosticsEnabled)
                    Debug.WriteLine($"{NormalWriteMessage32}{Registers.TPDM}{NormalWriteMessage33}{Registers.ASYN}{NormalWriteMessage34}{Registers.V54T}{NormalWriteMessage35}{Registers.V54A}{NormalWriteMessage35}{Registers.V54P}{NormalWriteMessage36}{Registers.RTS}");
                if (((old ^ data) & 0x80) != 0)
                    ConfigureStreams();
                break;
            case R6785Registers.ConnectionControlRegister:
                if (DiagnosticsEnabled)
                    Debug.WriteLine($"{NormalWriteMessage37}{Registers.Data[register]:x}");
                CheckStartHandshake();
                if (_connectState == R6785ConnectionState.Connected)
                {
                    if (Registers.DTR != 0)
                    {
                        Debug.WriteLine(NormalWriteMessage38);
                        SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.DSRShift, true);
                    }
                    else
                    {
                        Debug.WriteLine(NormalWriteMessage39);
                        SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.DSRShift, false);
                        SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.RLSDShift, false);
                    }
                }

                break;
            case R6785Registers.TransmitBufferRegister:
                Transmit(data);
                break;
            case R6785Registers.ParityStatusRegister:
                if (DiagnosticsEnabled)
                    Debug.WriteLine($"{NormalWriteMessage40}{Registers.PARSL}");
                break;
            case R6785Registers.AbortCodeRegister:
                WriteDownloadControl(data);
                break;
            case R6785Registers.PowerControlRegister:
                if (DiagnosticsEnabled)
                    Debug.WriteLine($"{NormalWriteMessage41}{Registers.Data[register]:x}");
                CheckStartHandshake();
                break;
            case R6785Registers.MemoryDataLowRegister:
                break;
            case R6785Registers.MemoryDataHighRegister:
                break;
            case R6785Registers.SoftResetControlRegister:
                if (DiagnosticsEnabled)
                    Debug.WriteLine($"{NormalWriteMessage42}{Registers.Data[register]:x}");
                if (_connectState == R6785ConnectionState.Connected && Registers.SCIBE != 0)
                    Trace.TraceWarning(NormalWriteMessage43);
                break;
            case R6785Registers.MemoryAddressLowRegister:
                break;
            case R6785Registers.MemoryAccessControlRegister:
                WriteDspMemory();
                break;
            case R6785Registers.BufferInterruptControlRegister:
                break;
            case R6785Registers.HostInterruptControlRegister:
                if (old != Registers.Data[register])
                    if (DiagnosticsEnabled)
                        Debug.WriteLine($"{NormalWriteMessage44}{Registers.Data[register]:x}");
                if (Registers.NCIE == 0)
                    Registers.NCIA = 0;
                if (Registers.NEWC != 0)
                {
                    if (Registers.SFRES != 0)
                    {
                        Registers.SFRES = 0;
                        Debug.WriteLine(NormalWriteMessage45);
                        SetReset(true);
                        SetReset(false);
                        Registers.NEWC = 1;
                        _bus.NotifySoftwareReset();
                    }
                    else
                    {
                        Registers.NEWC = 0;
                        if (Registers.NCIE != 0)
                            Registers.NCIA = 1;
                        if (DiagnosticsEnabled)
                            Debug.WriteLine($"{NormalWriteMessage46}{Registers.CONF:x}");
                    }

                    if (Registers.CONF == 0x81 && !_v8bisEnabled)
                    {
                        _v8bisEnabled = (DspRam[DspV8bisDetectorHostAudioSpanAddress] & 1) == 1;
                        if (_v8bisEnabled)
                        {
                            _bus.ResetNegotiation();
                            ConfigureStreams();
                        }
                    }
                }

                if ((old & (1 << 3)) == 0)
                    Registers.NEWS = 0;
                if (Registers.NEWS == 0)
                    Registers.NSIA = 0;
                break;
            case R6785Registers.ModulationControlRegister:
                if (((old ^ data) & R6785Registers.FIFOENMask) != 0)
                    _statusDirty = true;
                goto default;
            default:
                if (DiagnosticsEnabled)
                    Debug.WriteLine($"{NormalWriteMessage47}{register:x2}{NormalWriteMessage48}{data:x}");
                break;
        }

        UpdateInterrupt();
    }

    public void WriteRegister(int register, byte data)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(register);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(register, RegisterCount);
        if (_state == R6785OperatingState.Normal)
            NormalWrite(register, data);
    }
}
