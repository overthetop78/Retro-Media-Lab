using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
{
    public long NextEventTicks
    {
        get
        {
            if (PowerClockStopped)
            {
                return _powerState == FloppyControllerPowerState.Standby
                    ? long.MaxValue
                    : _powerDelay;
            }

            long next = Math.Min(
                _delay > 0 ? _delay : long.MaxValue,
                _drives.NextEventTicks);

            bool active = Active;

            for (int unit = 0; unit < FloppyConstants.DriveCount; unit++)
            {
                long unload = _unload[unit];

                if (unload > 0 &&
                    !(active && unit == _unit) &&
                    unload < next)
                {
                    next = unload;
                }
            }

            next = Math.Min(next, _writer.NextEventClocks);

            if (_indexSkipClocks > 0)
                next = Math.Min(next, _indexSkipClocks);

            if (_powerState == FloppyControllerPowerState.EnteringStandby)
                next = Math.Min(next, _powerDelay);

            return next;
        }
    }
}
