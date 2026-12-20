using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{

    public void Advance(int ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        if (_resetAsserted) return;
        var remaining = (long)ticks;
        while (remaining > 0)
        {
            if (PowerClockStopped)
            {
                if (_powerState == Upd765PowerState.Standby) return;
                var wake = Math.Min(remaining, _powerDelay);
                _powerDelay -= wake;
                remaining -= wake;
                if (_powerDelay == 0) _powerState = Upd765PowerState.Active;
                continue;
            }
            var powerState = _powerState;
            var powerDelay = _powerDelay;
            var generation = _generation;
            if (Active && !_drivePreparationWaiting)
            {
                var pins = _statusPins(_unit);
                if (_generation != generation || _resetAsserted) return;
                if ((pins & Upd765Constants.ReadyPin) == 0) FinishData(status: Upd765Constants.Abnormal | Upd765Constants.NotReady);
                else if (Writing && (pins & Upd765Constants.WriteProtectedPin) != 0) FinishData(Upd765Constants.WriteProtected);
                else if (_phase != Upd765Phase.DrivePrepare && (pins & Upd765Constants.FaultPin) != 0)
                    FinishData(status: Upd765Constants.Abnormal | Upd765Constants.EquipmentCheck);
                if (_generation != generation || _resetAsserted) return;
            }
            var delay = _delay;
            var phase = _phase;
            var indexSkip = _indexSkipClocks;
            var elapsed = Math.Min(remaining, NextEventTicks);
            _writer.Advance((int)elapsed);
            if (_generation != generation || _resetAsserted) return;
            _drives.Advance((int)elapsed);
            if (_generation != generation || _resetAsserted) return;
            bool active = Active;
            int activeUnit = _unit;
            for (int unit = 0; unit < Upd765Constants.DriveCount; unit++)
            {
                long unload = _unload[unit];
                if (unload <= 0 || (active && unit == activeUnit))
                    continue;

                if (unload <= elapsed)
                {
                    _unload[unit] = 0;
                    _loaded[unit] = false;
                }
                else
                {
                    _unload[unit] = unload - elapsed;
                }
            }
            remaining -= elapsed;
            if (indexSkip > 0 && _indexSkipClocks == indexSkip)
            {
                _indexSkipClocks = Math.Max(0, indexSkip - elapsed);
                if (_indexSkipClocks == 0 && _serialPhase == Upd765SerialPhase.SearchId) _reader.Reset();
            }
            if (powerState == Upd765PowerState.EnteringStandby && _powerState == powerState && _powerDelay == powerDelay)
            {
                _powerDelay -= elapsed;
                if (_powerDelay == 0) _powerState = Upd765PowerState.Standby;
            }
            if (_delay <= 0 || _delay != delay || _phase != phase) continue;
            _delay -= elapsed;
            if (_delay == 0)
            {
                if (_phase == Upd765Phase.Command && _parameterCount == _expected) ExecuteCommand();
                else if (_phase == Upd765Phase.DrivePrepare) CompleteDrivePreparation();
                else if (_phase == Upd765Phase.HeadLoad)
                {
                    _loaded[_unit] = true;
                    SearchSector();
                }
            }
        }
    }
}
