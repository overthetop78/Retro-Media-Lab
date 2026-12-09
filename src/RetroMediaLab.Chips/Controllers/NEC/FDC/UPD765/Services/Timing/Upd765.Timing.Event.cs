using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Interfaces;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public sealed partial class Upd765 : IUpd765
{
    public long NextEventTicks
    {
        get
        {
            if (PowerClockStopped) return _powerState == Upd765PowerState.Standby ? long.MaxValue : _powerDelay;
            var next = Math.Min(_delay > 0 ? _delay : long.MaxValue, _drives.NextEventTicks);
            for (var unit = 0; unit < C.DriveCount; unit++)
                if (_unload[unit] > 0) next = Math.Min(next, _unload[unit]);
            next = Math.Min(next, _writer.NextEventClocks);
            if (_indexSkipClocks > 0) next = Math.Min(next, _indexSkipClocks);
            return _powerState == Upd765PowerState.EnteringStandby ? Math.Min(next, _powerDelay) : next;
        }
    }
}
