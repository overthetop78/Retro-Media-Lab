using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    /// <summary>Impulsion active provenant de la tête ; seul son front d’assertion est consommé.</summary>
    public void SetUnseparatedData(bool asserted)
    {
        bool rising = asserted && !_readDataLevel;

        _readDataLevel = asserted;

        if (!rising ||
            _resetAsserted ||
            _serialPhase == SerialPhase.Inactive ||
            _serialPhase == SerialPhase.Writing)
        {
            return;
        }

        bool fullCell =
            _readPulseSeen &&
            _readPulseGap >= _serialBitPeriod;

        bool synchronizationReached =
            fullCell &&
            _readFullCellRun ==
                Intel8271Constants.SynchronizationZeroBits - 1;

        if (!fullCell)
        {
            _readFullCellRun = 1;
        }
        else if (_readFullCellRun <
                 Intel8271Constants.SynchronizationZeroBits)
        {
            _readFullCellRun++;
        }

        if (!_inSync && synchronizationReached)
        {
            _ploClockLevel = _clockWindow;
            _separatorSynchronized = true;

            _serialFraction = 0;
            _clockPulse = false;
            _dataPulse = false;

            _serialDataShift = 0;
            _serialClockShift = Intel8271Constants.NormalClocks;

            _serialZeroBits =
                Intel8271Constants.SynchronizationZeroBits - 1;

            _serialSyncArmed = true;
            _previousPulseWasClock = true;
        }

        bool clock;

        if (!_readPulseSeen)
        {
            clock = true;
        }
        else if (_phaseLockedSeparator &&
                 _separatorSynchronized)
        {
            clock = _clockWindow == _ploClockLevel;
        }
        else
        {
            bool samePhase = _phaseLockedSeparator
                ? fullCell
                : _clockWindow;

            clock = samePhase
                ? _previousPulseWasClock
                : !_previousPulseWasClock;
        }

        _previousPulseWasClock = clock;
        _readPulseSeen = true;
        _readPulseGap = 0;

        if (clock)
        {
            if (!_serialClockStarted)
            {
                _serialFraction = 0;
                _serialClockStarted = true;
            }

            _clockPulse = true;
        }
        else
        {
            _dataPulse = true;
        }

        PublishClockEvent();
    }

    private void TickSerialRead()
    {
        if (_readPulseSeen && _readPulseGap < _serialBitPeriod) _readPulseGap += _chipClockRatio;
        if (_awaitingData && --_serialRequestTicks <= 0) { Complete(Intel8271Constants.LateDma); return; }
        if (_serialPhase == SerialPhase.Writing) { TickSerialWrite(); return; }
        if (!_serialClockStarted) return;
        _serialFraction += _chipClockRatio;
        var bitPeriod = _serialBitPeriod;
        while (_serialFraction >= bitPeriod && SerialReading)
        {
            _serialFraction -= bitPeriod;
            ReceiveFmBit(_clockPulse, _dataPulse);
            _clockPulse = _dataPulse = false;
        }
    }

    private void ReceiveFmBit(bool clock, bool data)
    {
        if (_serialPhase == SerialPhase.WriteGap)
        {
            if (--_writeGapBits == 0) BeginSectorWrite();
            return;
        }
        _serialDataShift = (byte)((_serialDataShift << 1) | (data ? 1 : 0));
        _serialClockShift = (byte)((_serialClockShift << 1) | (clock ? 1 : 0));
        if (!_inSync)
        {
            if (clock && !data)
            {
                if (_serialZeroBits < Intel8271Constants.SynchronizationZeroBits)
                {
                    if (++_serialZeroBits == Intel8271Constants.SynchronizationZeroBits)
                        _serialSyncArmed = true;
                }
            }
            else _serialZeroBits = 0;
            if (_serialSyncArmed && (_serialClockShift == Intel8271Constants.AddressMarkClocks && _serialDataShift != Intel8271Constants.IndexAddressMark && IsAddressMark(_serialDataShift) || _serialClockShift == Intel8271Constants.IndexMarkClocks && _serialDataShift == Intel8271Constants.IndexAddressMark))
            {
                _serialBits = 0;
                _serialSyncArmed = false;
                _inSync = true;
                SerialAddressMark(_serialDataShift);
            }
            return;
        }
        if (++_serialBits < Intel8271Constants.BitsPerByte) return;
        _serialBits = 0;
        if (_serialClockShift != Intel8271Constants.NormalClocks) { Complete(Intel8271Constants.ClockError); return; }
        SerialByte(_serialDataShift);
    }
}
