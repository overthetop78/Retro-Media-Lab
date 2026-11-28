using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;
using RetroMediaLab.Chips.Dreamcast.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

internal static partial class DreamcastModem
{
    private const int CountryReserved = 0;
    private const int CountryJapan = 1;
    private const int CountryUsa = 2;
    private const int MakerSega = 0;
    private const int MakerRockwell = 1;
    private const int Type336K = 0;
    private const int TypeWireless = 2;

    private static readonly uint[] ModemId = [CountryUsa, (MakerRockwell << 4) | Type336K];
    private static readonly ModemRegisters Registers = new();
    private static readonly byte[] DspRam = new byte[0x1000];
    private static int _schedulerId;

    private enum ModemState
    {
        Invalid,
        Reset,
        Resetting,
        ControllerTest,
        DspTest,
        EndDsp,
        Normal
    }

    private static ModemState _state = ModemState.Invalid;

    private enum ConnectState
    {
        Disconnected,
        Dialing,
        Ringing,
        Handshaking,
        PreConnected,
        Connected,
        NegotiationComplete
    }

    private static ConnectState _connectState = ConnectState.Disconnected;
    private static float _txFifoSize;
    private static readonly Queue<byte> RxFifo = new();
    private static int _cyclesPerByte;
    private static float _txRxRatio = 1f;

    private static void UpdateInterrupt()
    {
        Registers.RDBIA = (byte)(Registers.RDBIE & Registers.RDBF);
        Registers.TDBIA = (byte)(Registers.TDBIE & Registers.TDBE);

        if ((Registers.NCIA | Registers.NSIA | Registers.RDBIA | Registers.TDBIA) != 0)
            HollyInterruptController.RaiseInterrupt(HollyInterruptId.Exp8Bit);
        else
            HollyInterruptController.CancelInterrupt(HollyInterruptId.Exp8Bit);
    }

    private static byte GetMaskedStatus(int register)
        => (byte)(DspRam[ModemRegisters.InterruptMaskAddress[register]] & Registers.Data[register]);

    private static void SetStatusBit(int register, int bit, bool value)
    {
        int mask = 1 << bit;
        if (((Registers.Data[register] & mask) != 0) != value)
        {
            if (Registers.NSIE == 0)
            {
                Registers.Data[register] = (byte)((Registers.Data[register] & ~mask) | (value ? mask : 0));
            }
            else
            {
                byte before = GetMaskedStatus(register);
                Registers.Data[register] = (byte)((Registers.Data[register] & ~mask) | (value ? mask : 0));
                if (before != GetMaskedStatus(register))
                    Registers.NSIA = 1;
            }
        }
    }

    private static ulong _lastDialTime;

#if DEBUG
    private static long _lastCommStats;
    private static int _sentBytes;
    private static int _receivedBytes;
    private static bool _memoryDumped;
#endif

    private sealed class NetIn : IModemInStream
    {
        public int Read() => ModemBbaPort.Transport?.ReadModem() ?? -1;
        public int Available() => ModemBbaPort.Transport?.ModemAvailable() ?? 0;
    }

    private sealed class NetOut : IModemOutStream
    {
        public void Write(byte value) => ModemBbaPort.Transport?.WriteModem(value);
    }

    private static readonly NetIn NetworkIn = new();
    private static readonly NetOut NetworkOut = new();
    private static IModemInStream _currentInput = NetworkIn;
    private static IModemOutStream _currentOutput = NetworkOut;

    private static readonly V42Protocol V42 = new(NetworkIn, NetworkOut);
    private static bool _v8bisEnabled;
    private static readonly V8bisProtocol V8bis = new();

    private static void UpdateRxFifoStatus()
    {
        if (RxFifo.Count != 0)
        {
            Registers.RBUFFER = RxFifo.Peek();
            Registers.RDBF = (byte)(RxFifo.Count >= ModemRegisters.RxFifoTrigger[(DspRam[0x32c] >> 6) & 3] ? 1 : 0);
            if (Registers.FIFOEN != 0)
                SetStatusBit(0x0c, 1, true);
            SetStatusBit(0x01, 1, RxFifo.Count >= 8);
        }
        else
        {
            Registers.RDBF = 0;
            if (Registers.FIFOEN != 0)
                SetStatusBit(0x0c, 1, false);
            SetStatusBit(0x01, 1, false);
        }
    }

    private static void ConfigureStreams()
    {
        if (_v8bisEnabled)
        {
            _currentInput = V8bis;
            _currentOutput = V8bis;
        }
        else if (Registers.ASYN == 0)
        {
            _currentInput = V42;
            _currentOutput = V42;
        }
        else
        {
            _currentInput = NetworkIn;
            _currentOutput = NetworkOut;
        }
    }

    private static bool SetModemSpeedFromConf()
    {
        ReadOnlySpan<int> v90Speeds =
        [
            0, 28800, 29333, 30667, 32000, 33333, 34667, 36000, 37333, 38667, 40000, 41333,
            42667, 44000, 45333, 46667, 48000, 49333, 50667, 52000, 53333, 54667, 56000
        ];
        ReadOnlySpan<int> v34Speeds =
        [
            0, 2400, 4800, 7200, 9600, 12000, 14400, 16800, 19200, 21600, 24000, 26400, 28800, 31200, 33600
        ];

        Registers.SPEED = 0;
        int speed;
        int rxSpeed = 0;
        switch (Registers.CONF)
        {
            default:
                if (Registers.CONF >= 0xe0 && Registers.CONF <= 0xf6)
                {
                    rxSpeed = v90Speeds[Registers.CONF - 0xe0];
                    if (rxSpeed == 0)
                        speed = 0;
                    else
                    {
                        DspRam[0x2e4] = (byte)(Registers.CONF - 0xe0);
                        speed = 33600;
                        Registers.SPEED = 0x10;
                        DspRam[0x2e5] = 0xd;
                    }
                }
                else if (Registers.CONF >= 0x90 && Registers.CONF <= 0x9d)
                {
                    if (Registers.CONF == 0x90)
                        speed = 0;
                    else
                    {
                        rxSpeed = 30000 + (Registers.CONF - 0x90) * 2000;
                        speed = 33600;
                        Registers.SPEED = 0x10;
                    }
                }
                else if (Registers.CONF >= 0xc0 && Registers.CONF <= 0xce)
                {
                    speed = v34Speeds[Registers.CONF - 0xc0];
                    if (speed != 0)
                        Registers.SPEED = (byte)(Registers.CONF - 0xc0 + 2);
                    DspRam[0x2e4] = (byte)(Registers.CONF - 0xc0);
                    DspRam[0x2e5] = DspRam[0x2e4];
                }
                else
                    speed = 0;
                break;
            case 0x31:
                speed = 14400;
                break;
            case 0x32:
                speed = 12000;
                break;
            case 0x34:
                speed = 9600;
                break;
            case 0x38:
                speed = 7200;
                break;
            case 0x76:
                speed = 14400;
                break;
            case 0x72:
                speed = 12000;
                break;
            case 0x74:
                speed = 9600;
                break;
            case 0x75:
                speed = 9600;
                break;
            case 0x78:
                speed = 7200;
                break;
            case 0x71:
                speed = 4800;
                break;
            case 0x70:
                speed = 0;
                break;
            case 0xb1:
                speed = 14400;
                break;
            case 0xb2:
                speed = 12000;
                break;
            case 0xb4:
                speed = 9600;
                break;
            case 0xb8:
                speed = 7200;
                break;
            case 0x14:
                speed = 9600;
                break;
            case 0x12:
                speed = 7200;
                break;
            case 0x11:
                speed = 4800;
                break;
            case 0x02:
                speed = 4800;
                break;
            case 0x01:
                speed = 2400;
                break;
            case 0x84:
                speed = 2400;
                break;
            case 0x82:
                speed = 1200;
                break;
            case 0x52:
                speed = 1200;
                break;
            case 0x51:
                speed = 600;
                break;
            case 0xa0:
                speed = 300;
                break;
            case 0xa8:
                speed = 300;
                break;
            case 0x23:
                speed = 4800;
                break;
            case 0x62:
                speed = 1200;
                break;
            case 0x60:
                speed = 300;
                break;
            case 0xa4:
                speed = 1200;
                rxSpeed = 75;
                break;
            case 0xa1:
                speed = 75;
                rxSpeed = 1200;
                break;
        }

        if (rxSpeed == 0)
            rxSpeed = speed;
        if (speed == 0)
        {
            Registers.SPEED = 0;
            _cyclesPerByte = Sh4Scheduler.MainClock * 8 / 300;
            _txRxRatio = 1f;
        }
        else
        {
            if (Registers.SPEED == 0)
            {
                Registers.SPEED = speed switch
                {
                    14400 => 7,
                    12000 => 6,
                    9600 => 5,
                    7200 => 8,
                    4800 => 4,
                    2400 => 3,
                    1200 => 2,
                    600 => 1,
                    _ => 0
                };
            }
            _cyclesPerByte = Sh4Scheduler.MainClock * 8 / speed;
            _txRxRatio = (float)speed / rxSpeed;
        }
        Trace.TraceInformation($"MODEM Connected {(Registers.ASYN != 0 ? "ASYNC" : "SYNC")} {rxSpeed}/{speed} bps");
        return speed != 0;
    }

    private static int ScheduledCallback(int tag, int cycles, int jitter, nint argument)
    {
#if DEBUG
        if (Environment.TickCount64 - _lastCommStats >= 2000)
        {
            if (_lastCommStats != 0)
            {
                Debug.WriteLine($"Stats sent {_sentBytes} ({_sentBytes / 2000.0:F2} kB/s) received {_receivedBytes} ({_receivedBytes / 2000.0:F2} kB/s) TDBE {Registers.TDBE} RDBF {Registers.RDBF}");
                _sentBytes = 0;
                _receivedBytes = 0;
            }
            _lastCommStats = Environment.TickCount64;
        }
#endif
        int callbackCycles = 0;
        switch (_state)
        {
            case ModemState.ControllerTest:
                ControllerTestEnd();
                break;
            case ModemState.DspTest:
                DspTestStart();
                break;
            case ModemState.EndDsp:
                DspTestEnd();
                break;
            case ModemState.Normal:
                Registers.NEWC = 0;
                switch (_connectState)
                {
                    case ConnectState.Dialing:
                        if (_lastDialTime != 0 && Sh4DreamcastRuntime.Scheduler.Now64() - _lastDialTime >= Sh4Scheduler.MainClock)
                        {
                            Debug.WriteLine("Switching to RINGING state");
                            _connectState = ConnectState.Ringing;
                            ScheduleCallback(100);
                        }
                        else
                        {
                            _lastDialTime = Sh4DreamcastRuntime.Scheduler.Now64();
                            Registers.TDBE = 1;
                            ScheduleCallback(1000);
                        }
                        break;
                    case ConnectState.Ringing:
                    case ConnectState.NegotiationComplete:
                        _lastDialTime = 0;
                        Debug.WriteLine($"\t\t *** {(_connectState == ConnectState.Ringing ? "RINGING" : "NEGO COMPLETE")} STATE ***");
                        Registers.NEWS = 1;
                        if (Registers.DATA == 0 && _connectState == ConnectState.Ringing)
                        {
                            SetStatusBit(0x0f, 3, true);
                            SetStatusBit(0x0b, 4, true);
                        }
                        break;
                    case ConnectState.Handshaking:
                        Debug.WriteLine("\t\t *** HANDSHAKING STATE ***");
                        if (Registers.CONF == 0xaa)
                            DspRam[0x302] |= 1 << 3;
                        Registers.NEWS = 1;
                        SetStatusBit(0x0f, 3, false);
                        SetStatusBit(0x0b, 4, false);
                        callbackCycles = Sh4Scheduler.MainClock / 1000 * 500;
                        _connectState = ConnectState.PreConnected;
                        break;
                    case ConnectState.PreConnected:
                        if (Registers.RLSDE != 0)
                            SetStatusBit(0x0f, 7, true);
                        bool validConfig;
                        if (Registers.CONF == 0xaa)
                        {
                            DspRam[0x302] |= 1 << 4;
                            DspRam[0x302] = (byte)((DspRam[0x302] & 0x1f) | (DspRam[0x304] & 0xe0));
                            DspRam[0x301] |= 1 << 4;
                            DspRam[0x303] |= 0xe1;
                            DspRam[0x2e3] = 5;
                            if ((DspRam[0x6a3] & 1) == 1 && (DspRam[0x6a2] & 0x20) == 0x20)
                            {
                                if (Sh4DreamcastRuntime.Content.GameId is "HDR-0113" or "HDR-0091")
                                    Registers.CONF = 0xce;
                                else
                                {
                                    Registers.CONF = (byte)(0xe0 | (DspRam[0x6a2] & 0x1f));
                                    DspRam[0x6c1] = 0xff;
                                    DspRam[0x6c2] = 0xff;
                                    DspRam[0x6c3] = 0x3f;
                                }
                            }
                            else
                                Registers.CONF = DspRam[0x309];
                            validConfig = SetModemSpeedFromConf();
                            DspRam[0x239] = 12;
                            if (Registers.NSIE != 0)
                            {
                                if ((DspRam[ModemRegisters.InterruptMaskAddress[0x12]] & (1 << 7)) != 0)
                                    Registers.NSIA = 1;
                            }
                        }
                        else
                            validConfig = SetModemSpeedFromConf();
                        if (Registers.NSIE != 0)
                        {
                            if ((DspRam[ModemRegisters.InterruptMaskAddress[0x0e]] & 0x1f) != 0)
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
                            _connectState = ConnectState.Disconnected;
                        }
                        else
                        {
                            Registers.ABCODE = 0;
                            SetStatusBit(0x0f, 4, true);
                            if (Registers.RTSDE != 0)
                                SetStatusBit(0x0f, 1, true);
                            SetStatusBit(0x0f, 6, true);
                            ModemBbaPort.Transport?.Start();
                            _connectState = ConnectState.Connected;
                        }
                        if (Registers.NSIE != 0)
                        {
                            if (DspRam[ModemRegisters.InterruptMaskAddress[0x14]] != 0)
                                Registers.NSIA = 1;
                        }
                        Registers.NEWS = 1;
                        DspRam[0x208] = 0xff;
                        DspRam[0x209] = 0xbf;
                        callbackCycles = Sh4Scheduler.MainClock / 1000000 * 238;
                        V42.Reset();
                        break;
                    case ConnectState.Connected:
#if DEBUG
                        if (!_memoryDumped)
                        {
                            _memoryDumped = true;
                            for (int i = 0; i < Registers.Data.Length; i++)
                                Debug.WriteLine($"modem_regs {i:x2} == {Registers.Data[i]:x2}");
                        }
#endif
                        callbackCycles = _cyclesPerByte;
                        _txFifoSize = Math.Max(_txFifoSize - _txRxRatio, 0f);
                        Registers.TDBE = (byte)(_txFifoSize == 0f ? 1 : 0);
                        if (_v8bisEnabled && V8bis.Completed())
                        {
                            _connectState = ConnectState.NegotiationComplete;
                            _v8bisEnabled = false;
                            ConfigureStreams();
                        }
                        if (RxFifo.Count < 16)
                        {
                            int value = _currentInput.Read();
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

    internal static partial void Init()
    {
        _schedulerId = Sh4DreamcastRuntime.Scheduler.Register(0, ScheduledCallback);
    }

    internal static partial void Reset()
    {
        ModemBbaPort.Transport?.Stop();
    }

    internal static partial void Term()
    {
        Reset();
        Sh4DreamcastRuntime.Scheduler.Unregister(_schedulerId);
        _schedulerId = -1;
    }

    private static void ScheduleCallback(int milliseconds)
    {
        Sh4DreamcastRuntime.Scheduler.Request(_schedulerId, Sh4Scheduler.MainClock / 1000 * milliseconds);
    }

    private static void SetReg16(int high, int low, ushort value)
    {
        Registers.Data[high] = (byte)(value >> 8);
        Registers.Data[low] = unchecked((byte)(value & 0xff));
    }

    private static void NormalDefaultRegs()
    {
        Debug.Assert(_state == ModemState.Normal);
        Array.Clear(Registers.Data);
        ModemRegisters.PowerOnDspRam.CopyTo(DspRam);
        Registers.CEQ = 1;
        Registers.CONF = 0x76;
        Registers.DATA = 1;
        Registers.DTMF = 1;
        Registers.HWRWK = 1;
        Registers.RDLE = 1;
        Registers.RDWK = 1;
        Registers.RLSDE = 1;
        Registers.TDE = 1;
        Registers.TLVL = 9;
        Registers.TDBE = 1;
        _connectState = ConnectState.Disconnected;
        _lastDialTime = 0;
        _txFifoSize = 0f;
        RxFifo.Clear();
        _v8bisEnabled = false;
        ConfigureStreams();
    }

    private static void DspTestEnd()
    {
        Debug.Assert(_state == ModemState.EndDsp);
        _state = ModemState.Normal;
        Debug.WriteLine("DSPTestEnd");
        NormalDefaultRegs();
    }

    private static void DspTestStart()
    {
        Debug.Assert(_state == ModemState.DspTest);
        _state = ModemState.EndDsp;
        Debug.WriteLine("DSPTestStart");
        Registers.TDBE = 1;
        SetReg16(0x1b, 0x1a, 0xf083);
        SetReg16(0x19, 0x18, 0x46ee);
        SetReg16(0x17, 0x16, 0x00fa);
        SetReg16(0x15, 0x14, 0x0a09);
        SetReg16(0x13, 0x12, 0x3730);
        SetReg16(0x11, 0x00, 0x2041);
        ScheduleCallback(50);
    }

    private static void ControllerTestEnd()
    {
        Debug.Assert(_state == ModemState.ControllerTest);
        _state = ModemState.DspTest;
        ScheduleCallback(50);
    }

    private static void ControllerTestStart()
    {
        Debug.Assert(_state == ModemState.Resetting);
        _state = ModemState.ControllerTest;
        Registers.TDBE = 1;
        SetReg16(0x1d, 0x1c, 0xea3c);
        SetReg16(0x1b, 0x1a, 0x5536);
        SetReg16(0x19, 0x18, 0x5f4c);
        SetReg16(0x17, 0x16, 0x3835);
        SetReg16(0x15, 0x14, 0x0801);
        SetReg16(0x13, 0x12, 0x3730);
        SetReg16(0x11, 0x00, 0x4241);
        ControllerTestEnd();
    }

    private static void ResetModem(uint value)
    {
        if (value == 0)
        {
            Array.Clear(Registers.Data);
            _state = ModemState.Reset;
            Debug.WriteLine("Modem reset start ...");
            ModemBbaPort.Transport?.Stop();
        }
        else
        {
            if (_state == ModemState.Reset)
            {
                Array.Clear(Registers.Data);
                _state = ModemState.Resetting;
                ControllerTestStart();
                Trace.TraceInformation("MODEM Reset");
            }
            Registers.Data[0x20] = unchecked((byte)value);
        }
    }

    private static void CheckStartHandshake()
    {
        if (Registers.DTR != 0 && (Registers.DATA != 0 || Registers.AUTO != 0)
            && (_connectState is ConnectState.Ringing or ConnectState.NegotiationComplete))
        {
            Debug.WriteLine("DTR asserted. starting handshaking");
            _connectState = ConnectState.Handshaking;
            ScheduleCallback(1);
        }
    }

    private static bool _wordDspRamWrite;
    private static bool _moduleDownload;
    private static uint _savedReg1b;
    private static byte _downloadCrc;

    private static void NormalWrite(int register, uint data)
    {
        uint old = Registers.Data[register];
        uint mask = ModemRegisters.WriteMask[register];
        Registers.Data[register] = (byte)((old & ~mask) | (data & mask));
        switch (register)
        {
            case 0x02:
                Registers.RTSDT = (byte)(Registers.RTSDE != 0 && _connectState == ConnectState.Connected ? 1 : 0);
                Debug.WriteLine($"reg02 = {Registers.Data[register]:x}");
                break;
            case 0x06:
                Debug.WriteLine($"PEN = {Registers.PEN}");
                if (Registers.PEN != 0)
                    Trace.TraceWarning("Parity not supported");
                if (Registers.HDLC != 0)
                    Trace.TraceWarning("HDLC mode not supported");
                break;
            case 0x08:
                Debug.WriteLine($"TPDM = {Registers.TPDM} ASYN = {Registers.ASYN} V54T,A,P = {Registers.V54T},{Registers.V54A},{Registers.V54P} RTS = {Registers.RTS}");
                if (((old ^ data) & 0x80) != 0)
                    ConfigureStreams();
                break;
            case 0x09:
                Debug.WriteLine($"reg09 = {Registers.Data[register]:x}");
                CheckStartHandshake();
                if (_connectState == ConnectState.Connected)
                {
                    if (Registers.DTR != 0)
                    {
                        Debug.WriteLine("DTR asserted");
                        SetStatusBit(0x0f, 4, true);
                    }
                    else
                    {
                        Debug.WriteLine("DTR reset");
                        SetStatusBit(0x0f, 4, false);
                        SetStatusBit(0x0f, 7, false);
                    }
                }
                break;
            case 0x10:
                if (_v8bisEnabled && Registers.RTS == 0)
                    V8bis.EmitTone(unchecked((byte)data));
                else if (_moduleDownload)
                    _downloadCrc = unchecked((byte)((_downloadCrc << 1) + ((_downloadCrc & 0x80) >> 7) + (data & 0xff)));
                else if (_connectState is ConnectState.Disconnected or ConnectState.Dialing)
                {
                    if (_connectState == ConnectState.Disconnected)
                    {
                        Trace.TraceInformation("MODEM Dialing");
                        _connectState = ConnectState.Dialing;
                        Registers.SECRXB = 0;
                    }
                    ScheduleCallback(100);
                }
                else if (_connectState == ConnectState.Connected && Registers.RTS != 0)
                {
#if DEBUG
                    _sentBytes++;
#endif
                    _currentOutput.Write(unchecked((byte)data));
                    Registers.TDBE = 0;
                    _txFifoSize += 1f;
                    if (Registers.FIFOEN != 0)
                    {
                        SetStatusBit(0x0d, 1, _txFifoSize <= 15f);
                        SetStatusBit(0x01, 2, _txFifoSize >= 8f);
                    }
                    else
                    {
                        SetStatusBit(0x0d, 1, false);
                        SetStatusBit(0x01, 2, true);
                    }
                }
                break;
            case 0x11:
                Debug.WriteLine($"PARSL = {Registers.PARSL}");
                break;
            case 0x14:
                Debug.WriteLine($"ABCODE = {Registers.Data[register]:x}");
                if (data is 0x4f or 0x5f)
                {
                    _savedReg1b = Registers.Data[0x1b];
                    Registers.Data[0x1b] = (byte)data;
                    _moduleDownload = true;
                    _downloadCrc = 0;
                }
                else if (data == 0 && _moduleDownload)
                {
                    Registers.SECTXB = 0xff;
                    Registers.SECRXB = _downloadCrc;
                    Registers.Data[0x1b] = (byte)_savedReg1b;
                    _moduleDownload = false;
                }
                break;
            case 0x15:
                Debug.WriteLine($"reg15 = {Registers.Data[register]:x}");
                CheckStartHandshake();
                break;
            case 0x18:
                break;
            case 0x19:
                _wordDspRamWrite = true;
                break;
            case 0x1a:
                Debug.WriteLine($"reg1a = {Registers.Data[register]:x}");
                if (_connectState == ConnectState.Connected && Registers.SCIBE != 0)
                    Trace.TraceWarning("Unexpected state: connected and SCIBE==1");
                break;
            case 0x1c:
                break;
            case 0x1d:
                if (Registers.MEMW != 0 && (old & (1 << 5)) == 0)
                    _wordDspRamWrite = false;
                if (Registers.MEACC != 0)
                {
                    Registers.MEACC = 0;
                    Registers.NEWS = 1;
                    int address = Registers.MEMADD_l | (Registers.MEMADD_h << 8);
                    if (Registers.MEMW != 0)
                    {
                        Debug.WriteLine($"DSPRam Write<{(_wordDspRamWrite ? 16 : 8)}> {address:x3} ({GetDspRamLabel((uint)address)}) = {Registers.MEDA & (_wordDspRamWrite ? 0xffff : 0xff):x}");
                        if (_wordDspRamWrite)
                        {
                            if ((address & 1) != 0)
                            {
                                DspRam[address] = (byte)(Registers.MEDA & 0xff);
                                DspRam[address + 1] = (byte)((Registers.MEDA >> 8) & 0xff);
                            }
                            else
                                BinaryPrimitives.WriteUInt16LittleEndian(DspRam.AsSpan(address), Registers.MEDA);
                        }
                        else
                            DspRam[address] = (byte)(Registers.MEDA & 0xff);
                        if ((address is 0x26b or 0x26c) && (Registers.MEDA & 0xff) != 0)
                            DspRam[0x26f] = 1;
                    }
                    else
                    {
                        if ((address & 1) != 0)
                            Registers.MEDA = (ushort)(DspRam[address] | (DspRam[address + 1] << 8));
                        else
                            Registers.MEDA = BinaryPrimitives.ReadUInt16LittleEndian(DspRam.AsSpan(address));
                        Debug.WriteLine($"DSPRam Read<16> {address:x3} ({GetDspRamLabel((uint)address)}) == {Registers.MEDA:x}");
                    }
                }
                break;
            case 0x1e:
                break;
            case 0x1f:
                if (old != Registers.Data[register])
                    Debug.WriteLine($"reg1f = {Registers.Data[register]:x}");
                if (Registers.NCIE == 0)
                    Registers.NCIA = 0;
                if (Registers.NEWC != 0)
                {
                    if (Registers.SFRES != 0)
                    {
                        Registers.SFRES = 0;
                        Debug.WriteLine("Soft Reset SET && NEWC, executing reset and init");
                        ResetModem(0);
                        ResetModem(1);
                        Registers.NEWC = 1;
                        Registers.Data[0x20] = 0;
                    }
                    else
                    {
                        Registers.NEWC = 0;
                        if (Registers.NCIE != 0)
                            Registers.NCIA = 1;
                        Debug.WriteLine($"NEWC CONF={Registers.CONF:x}");
                    }
                    if (Registers.CONF == 0x81 && !_v8bisEnabled)
                    {
                        _v8bisEnabled = (DspRam[0x439] & 1) == 1;
                        if (_v8bisEnabled)
                        {
                            V8bis.Reset();
                            ConfigureStreams();
                        }
                    }
                }
                if ((old & (1 << 3)) == 0)
                    Registers.NEWS = 0;
                if (Registers.NEWS == 0)
                    Registers.NSIA = 0;
                break;
            default:
                Debug.WriteLine($"ModemNormalWrite: reg {register:x2} = {data:x}");
                break;
        }
        UpdateInterrupt();
    }

    internal static partial uint ReadMemArea0_006(uint address, uint size)
    {
        int register = (int)((address & 0x7ff) >> 2);
        if (register < 0x100)
            return ModemId[register & 1];
        register -= 0x100;
        if (register < 0x21)
        {
            switch (_state)
            {
                case ModemState.Normal:
                    SetStatusBit(0x0f, 5, Registers.RTS != 0 && _connectState == ConnectState.Connected);
                    SetStatusBit(0x0b, 7, _connectState is ConnectState.Disconnected or ConnectState.NegotiationComplete);
                    SetStatusBit(0x0b, 6, _connectState is ConnectState.Disconnected or ConnectState.NegotiationComplete);
                    SetStatusBit(0x0b, 5, _connectState is ConnectState.Disconnected or ConnectState.NegotiationComplete);
                    if (Registers.FIFOEN != 0 || _moduleDownload)
                    {
                        SetStatusBit(0x0d, 1, _txFifoSize <= 15f);
                        SetStatusBit(0x01, 2, _txFifoSize >= 8f);
                    }
                    else
                    {
                        SetStatusBit(0x0d, 1, _txFifoSize == 0f);
                        SetStatusBit(0x01, 2, _txFifoSize >= 1f);
                    }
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
                            if (_connectState == ConnectState.Connected)
                                data = 0;
                            else
                                data = V8bis.DetectTone();
                            Registers.SECRXB = data;
                        }
                        Debug.WriteLine($"Read SECRXB == {data:x}");
                    }
                    else if (register == 0x17)
                        Debug.WriteLine($"Read SECTXB == {data:x}");
                    return data;
                case ModemState.ControllerTest:
                case ModemState.DspTest:
                case ModemState.EndDsp:
                    if (register == 0x10)
                        return 0;
                    return Registers.Data[register];
                case ModemState.Resetting:
                    return 0;
                default:
                    return 0;
            }
        }
        Debug.WriteLine($"modem reg {register:X3} read -- wtf is it ?");
        return 0;
    }

    internal static partial void WriteMemArea0_006(uint address, uint data, uint size)
    {
        int register = (int)((address & 0x7ff) >> 2);
        if (register < 0x100)
        {
            Debug.WriteLine($"modem reg {register:X3} write -- MODEM ID?!");
            return;
        }
        register -= 0x100;
        if (register < 0x20)
        {
            if (_state == ModemState.Normal)
                NormalWrite(register, data);
            else
                Debug.WriteLine($"modem reg {register:X3} write {data:X} -- undef state?");
            return;
        }
        if (register == 0x20)
        {
            ResetModem(data);
            return;
        }
        Debug.WriteLine($"modem reg {register:X3} write {data:X} -- wtf is it?");
    }

    internal static partial void Serialize(BinaryWriter writer)
    {
        Sh4DreamcastRuntime.Scheduler.Serialize(writer, _schedulerId);
        writer.Write(Registers.Data);
        writer.Write(DspRam);
        writer.Write((int)_state);
        writer.Write((int)_connectState);
        writer.Write(_lastDialTime);
    }

    internal static partial void Deserialize(BinaryReader reader, int version)
    {
        if (!Sh4Configuration.EmulateBba || version > 826)
            Sh4DreamcastRuntime.Scheduler.Deserialize(reader, _schedulerId);
        if (version >= 815)
        {
            reader.BaseStream.ReadExactly(Registers.Data);
            reader.BaseStream.ReadExactly(DspRam);
            _state = (ModemState)reader.ReadInt32();
            _connectState = (ConnectState)reader.ReadInt32();
            _lastDialTime = reader.ReadUInt64();
            if (version < 853)
                reader.ReadBoolean();
        }
        RxFifo.Clear();
        V42.Reset();
        _v8bisEnabled = false;
        V8bis.Reset();
        ConfigureStreams();
    }

    private static readonly SortedDictionary<uint, string> DspRamDescriptions = new()
    {
        [0x26b] = "EQM Baud Interval",
        [0x26C] = "Num EQM Samples",
        [0x26F] = "Saved Filtered EQM",
        [0x208] = "V.34 Remote Mode Data Rate Capability",
        [0x209] = "V.34 Remote Mode Data Rate Capability 2",
        [0x302] = "V.8 Status Bits 2",
        [0x303] = "V.8 Status Bits 3",
        [0x2e5] = "K56flex/V.34 Transmitter Speed",
        [0x2e4] = "K56flex/V.34 Receiver Speed",
        [0x239] = "Round Trip Far Echo Delay",
        [0x2e3] = "V.34 Symbol Rate Value",
        [0x247] = "NEWS Masking Register for 01",
        [0x246] = "NEWS Masking Register for 0A",
        [0x245] = "NEWS Masking Register for 0B",
        [0x244] = "NEWS Masking Register for 0C",
        [0x243] = "NEWS Masking Register for 0D",
        [0x242] = "NEWS Masking Register for 0E",
        [0x241] = "NEWS Masking Register for 0F",
        [0x089] = "NEWS Masking Register for CONF",
        [0x38a] = "NEWS Masking Register for ABCODE",
        [0x370] = "NEWS Masking Register for SECRXB",
        [0x371] = "NEWS Masking Register for SECTXB",
        [0x27d] = "NEWS Masking Register for 1A",
        [0x27c] = "NEWS Masking Register for 1B",
        [0x32c] = "Receive FIFO Trigger Level",
        [0x701] = "Receive FIFO Extension Enable",
        [0x702] = "Transmit FIFO Extension Enable",
        [0x309] = "V.34 Full-Duplex configuration",
        [0x312] = "Modulation mode V23 full",
        [0x313] = "Modulation mode V23 half",
        [0x382] = "V.34 Data Rate Mask",
        [0x383] = "V.34 Data Rate Mask 2",
        [0x21e] = "Minimum Period of Valid Ring Signal",
        [0x21f] = "Maximum Period of Valid Ring Signal",
        [0xaa0] = "TONEA LPGAIN",
        [0xaa1] = "TONEA Biquad1 A3",
        [0xaa2] = "TONEA Biquad1 A2",
        [0xaa3] = "TONEA Biquad1 A1",
        [0xaa4] = "TONEA Biquad1 B2",
        [0xaa5] = "TONEA Biquad1 B1",
        [0xaa6] = "TONEB LPGAIN",
        [0xaa7] = "TONEB Biquad1 A3",
        [0xaa8] = "TONEB Biquad1 A2",
        [0xaa9] = "TONEB Biquad1 A1",
        [0xaaa] = "TONEB Biquad1 B2",
        [0xaab] = "TONEB Biquad1 B1",
        [0xaac] = "TONEC LPGAIN",
        [0xaad] = "TONEC Biquad1 A3",
        [0xaae] = "TONEC Biquad1 A2",
        [0xaaf] = "TONEC Biquad1 A1",
        [0xab0] = "TONEC Biquad1 B2",
        [0xab1] = "TONEC Biquad1 B1",
        [0xab2] = "PreFilter Biquad1 A3",
        [0xab3] = "PreFilter Biquad1 A2",
        [0xab4] = "PreFilter Biquad1 A1",
        [0xab5] = "PreFilter Biquad1 B2",
        [0xab6] = "PreFilter Biquad1 B1",
        [0xab8] = "TONEA THRESHU",
        [0xab9] = "TONEB THRESHU",
        [0xaba] = "TONEC THRESHU",
        [0xba0] = "TONEA LPFBK",
        [0xba1] = "TONEA Biquad2 A3",
        [0xba2] = "TONEA Biquad2 A2",
        [0xba3] = "TONEA Biquad2 A1",
        [0xba4] = "TONEA Biquad2 B2",
        [0xba5] = "TONEA Biquad2 B1",
        [0xba6] = "TONEB LPFBK",
        [0xba7] = "TONEB Biquad2 A3",
        [0xba8] = "TONEB Biquad2 A2",
        [0xba9] = "TONEB Biquad2 A1",
        [0xbaa] = "TONEB Biquad2 B2",
        [0xbab] = "TONEB Biquad2 B1",
        [0xbac] = "TONEC LPFBK",
        [0xbad] = "TONEC Biquad2 A3",
        [0xbae] = "TONEC Biquad2 A2",
        [0xbaf] = "TONEC Biquad2 A1",
        [0xbb0] = "TONEC Biquad2 B2",
        [0xbb1] = "TONEC Biquad2 B1",
        [0xbb2] = "PreFilter Biquad2 A3",
        [0xbb3] = "PreFilter Biquad2 A2",
        [0xbb4] = "PreFilter Biquad2 A1",
        [0xbb5] = "PreFilter Biquad2 B2",
        [0xbb6] = "PreFilter Biquad2 B1",
        [0xbb8] = "TONEA THRESHL",
        [0xbb9] = "TONEB THRESHL",
        [0xbba] = "TONEC THRESHL",
        [0x29c] = "DTMF Low Band Power Level",
        [0x29b] = "DTMF Low Band Power Level 2",
        [0x29e] = "DTMF High Band Power Level",
        [0x29d] = "DTMF High Band Power Level 2",
        [0x218] = "DTMF Tone Duration 2",
        [0x2db] = "DTMF Tone Duration",
        [0x219] = "DTMF Interdigit Delay 2",
        [0x2dc] = "DTMF Interdigit Delay",
        [0x304] = "V.8 Control Register 1",
        [0x305] = "V.8 Control Register 2",
        [0x306] = "V.8 Control Register 3",
        [0x307] = "V.8 Control Register 4",
        [0x308] = "V.8 Control Register 5",
        [0x13f] = "V.34 Asymmetric Data Rates Enable / No Automode to FSK",
        [0x100] = "V.34 PREDIS and TLDDIS",
        [0x105] = "V.34 Spectral Parameters Control",
        [0x101] = "V.34 Baud Rate Mask (BRM)",
        [0x2c1] = "V.32/V.32 bis R1 Mask",
        [0x2c0] = "V.32/V.32 bis R1 Mask 2",
        [0x2c3] = "V.32/V.32 bis R2 Mask",
        [0x2c2] = "V.32/V.32 bis R2 Mask 2",
        [0x2c5] = "V.32 bis R4 Mask",
        [0x2c4] = "V.32 bis R4 Mask 2",
        [0x2c7] = "V.32 bis R5 Mask",
        [0x2c6] = "V.32 bis R5 Mask 2",
        [0x6a2] = "Desired V.90 Receive Speed",
        [0x6a3] = "V.90 Host Control",
        [0x3db] = "Transmitter Output Level Gain (G) - All Modes",
        [0x3da] = "Transmitter Output Level Gain (G) - All Modes 2",
        [0xb57] = "Transmitter Output Level Gain (G) - FSK Modes",
        [0x3a5] = "ARA-in-RAM Enable",
        [0x10d] = "V.21/V.23 CTS Mark Qualify / RLSD Overwrite Control / Extended RTH Control",
        [0x6c1] = "V.90 Server DPCM Tx Data Rate Mask 1",
        [0x6c2] = "V.90 Server DPCM Tx Data Rate Mask 2",
        [0x6c3] = "V.90 Server DPCM Tx Data Rate Mask 3",
        [0x09f] = "Available modulation types?",
        [0x439] = "V.8bis Detector / Host AudioSpan",
        [0x3e1] = "Voice path control bits",
        [0x20c] = "Eye Quality Monitor",
        [0x810] = "V.90/K56 Eye Quality Monitor",
        [0x202] = "RTS-CTS Delay",
        [0x203] = "RTS-CTS Delay 2",
        [0x270] = "RLSD Drop Out Timer",
        [0x271] = "RLSD Drop Out Timer 2",
    };

    private static string GetDspRamLabel(uint address)
    {
        if (!DspRamDescriptions.TryGetValue(address, out string? label))
            return "?";
        return label;
    }
}
