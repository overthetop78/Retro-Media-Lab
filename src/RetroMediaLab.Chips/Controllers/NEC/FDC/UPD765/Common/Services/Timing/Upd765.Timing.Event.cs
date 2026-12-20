using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{
    public long NextEventTicks
    {
        get
        {
            if (PowerClockStopped)
            {
                return _powerState == Upd765PowerState.Standby
                    ? long.MaxValue
                    : _powerDelay;
            }

            long next = Math.Min(
                _delay > 0 ? _delay : long.MaxValue,
                _drives.NextEventTicks);

            bool active = Active;

            for (int unit = 0; unit < Upd765Constants.DriveCount; unit++)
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

            if (_powerState == Upd765PowerState.EnteringStandby)
                next = Math.Min(next, _powerDelay);

            return next;
        }
    }
}
