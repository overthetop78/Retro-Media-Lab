using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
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
                if (_powerState == FloppyControllerPowerState.Standby) return;
                var wake = Math.Min(remaining, _powerDelay);
                _powerDelay -= wake;
                remaining -= wake;
                if (_powerDelay == 0) _powerState = FloppyControllerPowerState.Active;
                continue;
            }
            var powerState = _powerState;
            var powerDelay = _powerDelay;
            var generation = _generation;
            if (Active && !_drivePreparationWaiting)
            {
                var pins = _statusPins(_unit);
                if (_generation != generation || _resetAsserted) return;
                if ((pins & FloppyConstants.ReadyPin) == 0) FinishData(status: FloppyConstants.Abnormal | FloppyConstants.NotReady);
                else if (Writing && (pins & FloppyConstants.WriteProtectedPin) != 0) FinishData(FloppyConstants.WriteProtected);
                else if (_phase != FloppyControllerPhase.DrivePrepare && (pins & FloppyConstants.FaultPin) != 0)
                    FinishData(status: FloppyConstants.Abnormal | FloppyConstants.EquipmentCheck);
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
            for (int unit = 0; unit < FloppyConstants.DriveCount; unit++)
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
                if (_indexSkipClocks == 0 && _serialPhase == FloppyControllerSerialPhase.SearchId) _reader.Reset();
            }
            if (powerState == FloppyControllerPowerState.EnteringStandby && _powerState == powerState && _powerDelay == powerDelay)
            {
                _powerDelay -= elapsed;
                if (_powerDelay == 0) _powerState = FloppyControllerPowerState.Standby;
            }
            if (_delay <= 0 || _delay != delay || _phase != phase) continue;
            _delay -= elapsed;
            if (_delay == 0)
            {
                if (_phase == FloppyControllerPhase.Command && _parameterCount == _expected) ExecuteCommand();
                else if (_phase == FloppyControllerPhase.DrivePrepare) CompleteDrivePreparation();
                else if (_phase == FloppyControllerPhase.HeadLoad)
                {
                    _loaded[_unit] = true;
                    SearchSector();
                }
            }
        }
    }
}
