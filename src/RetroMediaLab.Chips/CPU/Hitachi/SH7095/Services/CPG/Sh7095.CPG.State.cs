using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void SaveClockState(Span<byte> data)
    {
        data[C.ClockStateOffset] = (byte)_clockMode;
        data[C.ClockStateOffset + 1] = _clockPauseRequest ? (byte)1 : (byte)0;
        data[C.ClockStateOffset + 2] = (byte)_clockState;
    }

    private void LoadClockState(ReadOnlySpan<byte> data)
    {
        _clockPauseRequest = data[C.ClockStateOffset + 1] != 0;
        _clockState = (Sh7095ClockState)data[C.ClockStateOffset + 2];
    }

    private static bool CanLoadClockState(ReadOnlySpan<byte> data)
    {
        if (data[C.ClockStateOffset] is < 4 or > 6 || data[C.ClockStateOffset + 1] > 1
            || data[C.ClockStateOffset + 2] > 2 || data[C.ClockStateOffset + 3] != 0) return false;
        var state = (Sh7095ClockState)data[C.ClockStateOffset + 2];
        var power = (Sh7095PowerState)data[C.PowerStateOffset];
        return state == Sh7095ClockState.Running
            || state == Sh7095ClockState.Paused && power == Sh7095PowerState.Standby
            || state == Sh7095ClockState.Stabilizing && power == Sh7095PowerState.Stabilizing;
    }
}
