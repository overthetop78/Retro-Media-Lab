namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private Action<bool>? _serialTransmitChanged, _serialClockChanged;
    public bool SerialReceiveInput => _serialRxInput;
    public bool SerialClockInput => _serialClockInput;
    public bool SerialClockIsOutput => (_io[2] & 2) == 0 && ((_io[0] & 0x80) != 0 || (_io[2] & 1) != 0);
    public bool SerialTransmitOutput { get { SynchronizeSerialPins(); return _serialTxOutput; } }
    public bool SerialClockOutput
    {
        get
        {
            if (!SynchronizeSerialPins()) return _serialClockOutput;
            if ((_io[0] & 0x80) == 0 && SerialClockIsOutput && _serialClockChanged is null)
                _serialClockOutput = ((Ticks - _serialClockOrigin) / (SerialBitClocks(_io[0], _io[1]) / 2) & 1) == 0;
            return _serialClockOutput;
        }
    }

    public Action<bool>? SerialTransmitChanged
    {
        get => _serialTransmitChanged;
        set { if (!SynchronizeSerialPins()) return; _serialTransmitChanged = value; UpdateSerialTransmitDeadline(); SchedulePeripheralEvent(); }
    }
    public Action<bool>? SerialClockChanged
    {
        get => _serialClockChanged;
        set
        {
            uint generation = _signalGeneration;
            bool level = SerialClockOutput;
            if (generation != _signalGeneration) return;
            _serialClockChanged = value; _serialClockOutput = level;
            UpdateSerialClockSchedule();
            if (generation == _signalGeneration) SchedulePeripheralEvent();
        }
    }

    private bool SynchronizeSerialPins()
    {
        uint generation = _signalGeneration;
        Cpu.SynchronizeBusClock();
        if (generation != _signalGeneration) return false;
        SynchronizePeripherals();
        return generation == _signalGeneration;
    }

    public void SetSerialReceiveInput(bool level)
    {
        if (_serialRxInput == level) return;
        if (!SynchronizeSerialPins() || _serialRxInput == level) return;
        _serialRxInput = level;
        if (!level && (_io[0] & 0x80) == 0) BeginSerialReceive();
        SchedulePeripheralEvent();
    }

    public void SetSerialClockInput(bool level)
    {
        if (_serialClockInput == level) return;
        if (!SynchronizeSerialPins() || _serialClockInput == level) return;
        _serialClockInput = level;
        if (SerialModuleStopped || (_io[2] & 2) == 0) return;
        uint generation = _signalGeneration;
        if ((_io[0] & 0x80) != 0)
        {
            if (!level)
            {
                BeginSerialReceive(); ClockSerialTransmit();
            }
            else
            {
                if (_serialRxStage != 0) SampleSerialReceive();
                if (generation == _signalGeneration && _serialTxLength != 0 && _serialTxPosition == 7)
                    FinishSerialTransmitFrame(Ticks);
            }
        }
        else if (!level)
        {
            if (_serialTxLength != 0)
            {
                _serialTxPulses++;
                if (_serialTxPulses == 16) { _serialTxPulses = 0; ClockSerialTransmit(); }
            }
        }
        else if (_serialRxStage != 0)
        {
            _serialRxPulses++;
            if (_serialRxPulses == (_serialRxStage == 1 ? 8 : 16)) SampleSerialReceive();
        }
        if (generation != _signalGeneration) return;
        UpdateSerialClockSchedule();
        if (generation == _signalGeneration) SchedulePeripheralEvent();
    }

    private void DriveSerialTransmit(bool level)
    {
        if (_serialTxOutput == level) return;
        _serialTxOutput = level; _serialTransmitChanged?.Invoke(level);
    }
    private void DriveSerialClock(bool level)
    {
        if (_serialClockOutput == level) return;
        _serialClockOutput = level; _serialClockChanged?.Invoke(level);
    }

    private void ClockSerialInternal()
    {
        bool level = !_serialClockOutput;
        uint generation = _signalGeneration;
        _serialNextClock = 0;
        if ((_io[0] & 0x80) != 0)
        {
            if (!level)
            {
                BeginSerialReceive(); ClockSerialTransmit();
                if (generation != _signalGeneration) return;
                DriveSerialClock(false);
            }
            else
            {
                DriveSerialClock(true);
                if (generation != _signalGeneration) return;
                if (_serialRxStage != 0) SampleSerialReceive();
                if (generation == _signalGeneration && _serialTxLength != 0 && _serialTxPosition == 7)
                    FinishSerialTransmitFrame(Ticks);
            }
        }
        else DriveSerialClock(level);
        if (generation == _signalGeneration) UpdateSerialClockSchedule();
    }

    private void UpdateSerialClockSchedule()
    {
        if (SerialModuleStopped) { _serialNextClock = 0; return; }
        bool sync = (_io[0] & 0x80) != 0;
        bool receiving = (_io[2] & 0x10) != 0 && (_io[4] & 0x38) == 0;
        if (!SerialClockIsOutput || (sync ? _serialTxLength == 0 && !receiving : _serialClockChanged is null))
        {
            _serialNextClock = 0;
            if (sync && SerialClockIsOutput) DriveSerialClock(true);
            return;
        }
        if (_serialNextClock != 0 && _serialNextClock > Ticks) return;
        ulong half = SerialBitClocks(_io[0], _io[1]) / 2;
        _serialNextClock = sync ? Ticks + half
            : _serialClockOrigin + ((Ticks - _serialClockOrigin) / half + 1) * half;
    }
}
