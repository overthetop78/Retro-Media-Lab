using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    /// <summary>Inject an already decoded, completed frame. Pin sampling remains available independently.</summary>
    public void ReceiveSerial(byte data) => ReceiveSerial(data, false);
    public void ReceiveSerial(byte data, bool multiprocessorBit)
    {
        Cpu.SynchronizeBusClock(); SynchronizePeripherals();
        if (SerialModuleStopped || (_io[2] & 0x10) == 0 || (_io[4] & 0x38) != 0) return;
        CommitSerialReceive(data, 0, multiprocessorBit, _io[0]);
        bool clockMayChange = (_io[0] & 0x80) != 0 && SerialClockIsOutput;
        if (clockMayChange) UpdateSerialClockSchedule();
        if (clockMayChange || _serialRxSample != 0
            || (_io[0x1b3] & 7) == 1 && ((_io[0x71] | _io[0x72]) & 3) != 0)
            SchedulePeripheralEvent();
    }

    private void CommitSerialReceive(byte data, byte errors, bool extra, byte mode)
    {
        // The frame's latched SMR selects the format, not a later register write.
        if ((mode & 0x84) == SciMp && !AcceptMultiprocessorFrame(extra)) return;
        if ((_io[4] & 0x40) != 0) errors |= 0x20;
        else
        {
            _io[5] = (byte)((mode & 0xc0) == 0x40 ? data & 0x7f : data);
            if (errors == 0) SetSerialFlags(0x40);
        }
        SetSerialFlags(errors); UpdateInterrupt();
    }

    private void BeginSerialReceive()
    {
        if (SerialModuleStopped || (_io[2] & 0x10) == 0 || (_io[4] & 0x38) != 0 || _serialRxStage != 0) return;
        _serialRxMode = _io[0]; _serialRxBrr = _io[1];
        _serialRxShift = _serialRxExtra = _serialRxErrors = _serialRxPulses = 0;
        _serialRxStage = (_io[0] & 0x80) == 0 ? (byte)1 : (byte)2;
        if ((_io[0] & 0x80) == 0 && (_io[2] & 2) == 0)
        {
            ulong basic = SerialBitClocks(_serialRxMode, _serialRxBrr) / 16;
            _serialRxSample = _serialClockOrigin + ((Ticks - _serialClockOrigin) / basic + 8) * basic;
        }
        else _serialRxSample = 0;
    }

    private void SampleSerialReceive()
    {
        if (SerialModuleStopped || (_io[2] & 0x10) == 0 || (_io[4] & 0x38) != 0) { _serialRxStage = 0; _serialRxSample = 0; return; }
        if (_serialRxStage == 0) return;
        int bits = (_serialRxMode & 0x80) != 0 || (_serialRxMode & 0x40) == 0 ? 8 : 7;
        bool sync = (_serialRxMode & 0x80) != 0;
        if (_serialRxStage == 1)
        {
            if (_serialRxInput) { _serialRxStage = 0; _serialRxSample = 0; return; }
        }
        else if (_serialRxStage - 2 < bits)
        {
            if (_serialRxInput) _serialRxShift |= (byte)(1 << (_serialRxStage - 2));
            if (sync && _serialRxStage == bits + 1) { CompleteSerialReceiveFrame(); return; }
        }
        else if (!sync && (_serialRxMode & 0x24) != 0 && _serialRxStage == bits + 2)
        {
            _serialRxExtra = _serialRxInput ? (byte)1 : (byte)0;
            if ((_serialRxMode & 4) == 0)
            {
                int parity = (BitOperations.PopCount((uint)_serialRxShift) & 1) ^ ((_serialRxMode >> 4) & 1);
                if (_serialRxExtra != parity) _serialRxErrors |= 8;
            }
        }
        else
        {
            if (!_serialRxInput) _serialRxErrors |= 0x10;
            CompleteSerialReceiveFrame(); return;
        }
        _serialRxStage++;
        if (_serialRxSample != 0) _serialRxSample += SerialBitClocks(_serialRxMode, _serialRxBrr);
        _serialRxPulses = 0;
    }

    private void CompleteSerialReceiveFrame()
    {
        _serialRxStage = 0; _serialRxSample = 0; _serialRxPulses = 0;
        CommitSerialReceive(_serialRxShift, _serialRxErrors, _serialRxExtra != 0, _serialRxMode);
    }
}
