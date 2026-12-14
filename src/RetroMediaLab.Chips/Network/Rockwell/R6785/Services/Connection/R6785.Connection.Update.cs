using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    public int Advance()
    {
        int callbackCycles = 0;
        switch (_state)
        {
            case R6785OperatingState.ControllerTest:
                ControllerTestEnd();
                break;
            case R6785OperatingState.DspTest:
                DspTestStart();
                break;
            case R6785OperatingState.EndDsp:
                DspTestEnd();
                break;
            case R6785OperatingState.Normal:
                Registers.NEWC = 0;
                switch (_connectState)
                {
                    case R6785ConnectionState.Dialing:
                        if (_lastDialTime != 0 && _bus.NowTicks - _lastDialTime >= (ulong)_bus.ClockFrequency)
                        {
                            Debug.WriteLine(AdvanceMessage8);
                            _statusDirty = true;
                            _connectState = R6785ConnectionState.Ringing;
                            ScheduleCallback(DialPollDelayMilliseconds);
                        }
                        else
                        {
                            _lastDialTime = _bus.NowTicks;
                            Registers.TDBE = 1;
                            ScheduleCallback(DialTimeoutMilliseconds);
                        }

                        break;
                    case R6785ConnectionState.Ringing:
                    case R6785ConnectionState.NegotiationComplete:
                        _lastDialTime = 0;
                        if (DiagnosticsEnabled)
                            Debug.WriteLine($"{AdvanceMessage9}{(_connectState == R6785ConnectionState.Ringing ? AdvanceMessage10 : AdvanceMessage11)}{AdvanceMessage12}");
                        Registers.NEWS = 1;
                        if (Registers.DATA == 0 && _connectState == R6785ConnectionState.Ringing)
                        {
                            SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.RIShift, true);
                            SetStatusBit(R6785Registers.ToneStatusRegister, R6785Registers.ATV25Shift, true);
                        }

                        break;
                    case R6785ConnectionState.Handshaking:
                        Debug.WriteLine(AdvanceMessage13);
                        if (Registers.CONF == 0xaa)
                            DspRam[DspV8StatusBits2Address] |= 1 << 3;
                        Registers.NEWS = 1;
                        SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.RIShift, false);
                        SetStatusBit(R6785Registers.ToneStatusRegister, R6785Registers.ATV25Shift, false);
                        callbackCycles = _bus.ClockFrequency / 1000 * 500;
                        _statusDirty = true;
                        _connectState = R6785ConnectionState.PreConnected;
                        break;
                    case R6785ConnectionState.PreConnected:
                        if (Registers.RLSDE != 0)
                            SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.RLSDShift, true);
                        bool validConfig;
                        if (Registers.CONF == 0xaa)
                        {
                            DspRam[DspV8StatusBits2Address] |= 1 << 4;
                            DspRam[DspV8StatusBits2Address] = (byte)((DspRam[DspV8StatusBits2Address] & 0x1f) | (DspRam[DspV8ControlRegister1Address] & 0xe0));
                            DspRam[DspMemory301Address] |= 1 << 4;
                            DspRam[DspV8StatusBits3Address] |= 0xe1;
                            DspRam[DspV34SymbolRateValueAddress] = 5;
                            if (Revision == R6785Revision.R6785_19 && (DspRam[DspV90HostControlAddress] & 1) == 1 && (DspRam[DspDesiredV90ReceiveSpeedAddress] & 0x20) == 0x20)
                            {
                                if (_bus.TryGetConnectionConfiguration(out byte configuration))
                                    Registers.CONF = configuration;
                                else
                                {
                                    Registers.CONF = (byte)(0xe0 | (DspRam[DspDesiredV90ReceiveSpeedAddress] & 0x1f));
                                    DspRam[DspV90ServerDPCMTxDataRateMask1Address] = 0xff;
                                    DspRam[DspV90ServerDPCMTxDataRateMask2Address] = 0xff;
                                    DspRam[DspV90ServerDPCMTxDataRateMask3Address] = 0x3f;
                                }
                            }
                            else
                                Registers.CONF = DspRam[DspV34FullDuplexConfigurationAddress];
                            validConfig = SetModemSpeedFromConf();
                            DspRam[DspRoundTripFarEchoDelayAddress] = 12;
                            if (Registers.NSIE != 0)
                            {
                                if ((DspRam[R6785Registers.InterruptMaskAddress[0x12]] & (1 << 7)) != 0)
                                    Registers.NSIA = 1;
                            }
                        }
                        else
                            validConfig = SetModemSpeedFromConf();
                        if (Registers.NSIE != 0)
                        {
                            if ((DspRam[R6785Registers.InterruptMaskAddress[0x0e]] & 0x1f) != 0)
                                Registers.NSIA = 1;
                        }

                        if (Registers.AUTO == 1)
                        {
                            Registers.DATA = 1;
                            Registers.AUTO = 0;
                        }

                        if (!validConfig)
                        {
                            Registers.ABCODE = 1;
                            _statusDirty = true;
                            _connectState = R6785ConnectionState.Disconnected;
                        }
                        else
                        {
                            Registers.ABCODE = 0;
                            SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.DSRShift, true);
                            if (Registers.RTSDE != 0)
                                SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.RTSDTShift, true);
                            SetStatusBit(R6785Registers.CarrierStatusRegister, R6785Registers.FEDShift, true);
                            _bus.SetLineState(true);
                            _statusDirty = true;
                            _connectState = R6785ConnectionState.Connected;
                        }

                        if (Registers.NSIE != 0)
                        {
                            if (DspRam[R6785Registers.InterruptMaskAddress[0x14]] != 0)
                                Registers.NSIA = 1;
                        }

                        Registers.NEWS = 1;
                        DspRam[DspV34RemoteModeDataRateCapabilityAddress] = 0xff;
                        DspRam[DspV34RemoteModeDataRateCapability2Address] = 0xbf;
                        callbackCycles = _bus.ClockFrequency / 1000000 * 238;
                        _bus.ResetDataProtocol();
                        break;
                    case R6785ConnectionState.Connected:
                        callbackCycles = _cyclesPerByte;
                        if (_txFifoSize != 0f)
                            _statusDirty = true;
                        _txFifoSize = Math.Max(_txFifoSize - _txRxRatio, 0f);
                        Registers.TDBE = (byte)(_txFifoSize == 0f ? 1 : 0);
                        if (_v8bisEnabled && _bus.NegotiationCompleted)
                        {
                            _statusDirty = true;
                            _connectState = R6785ConnectionState.NegotiationComplete;
                            _v8bisEnabled = false;
                            ConfigureStreams();
                        }

                        if (RxFifo.Count < ReceiveFifoCapacity)
                        {
                            int value = _bus.Read();
                            if (value >= 0)
                            {
                                RxFifo.Enqueue((byte)value);
                                UpdateRxFifoStatus();
                            }
                        }

                        break;
                    default:
                        break;
                }

                break;
            default:
                break;
        }

        UpdateInterrupt();
        return callbackCycles;
    }
}
