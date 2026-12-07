using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    /// <summary>Avance directement jusqu'aux événements, sans boucler sur chaque cycle de bus.</summary>
    public void Advance(int ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        Span<bool> completed = stackalloc bool[C.UnitCount];
        while (ticks > 0)
        {
            var elapsed = _delay > 0 ? Math.Min(ticks, _delay) : ticks;
            if (_searchTimeout > 0) elapsed = Math.Min(elapsed, _searchTimeout);
            for (var unit = 0; unit < C.UnitCount; unit++)
                if (_seekDelays[unit] > 0) elapsed = Math.Min(elapsed, _seekDelays[unit]);
            var commandEnded = _delay > 0 && _delay == elapsed;
            var searchExpired = _searchTimeout > 0 && _searchTimeout == elapsed;
            if (_delay > 0) _delay -= elapsed;
            if (_searchTimeout > 0) _searchTimeout -= elapsed;
            for (var unit = 0; unit < C.UnitCount; unit++)
            {
                completed[unit] = _seekDelays[unit] > 0 && _seekDelays[unit] == elapsed;
                if (_seekDelays[unit] > 0) _seekDelays[unit] -= elapsed;
            }
            ticks -= elapsed;
            _activity = Math.Max(0, _activity - elapsed);
            AdvanceRotation(elapsed);
            AdvanceSearchClock(elapsed);
            if (searchExpired) Finish(C.Timeout);
            else if (commandEnded) ExecuteEvent();
            for (var unit = 0; unit < C.UnitCount; unit++)
                if (completed[unit]) DriveSeekCompleted(unit);
        }
    }
}
