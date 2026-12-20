using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void SaveClockState(Span<byte> data)
    {
        data[Sh7095Constants.ClockStateOffset] = (byte)_clockMode;
        data[Sh7095Constants.ClockStateOffset + 1] = _clockPauseRequest ? (byte)1 : (byte)0;
        data[Sh7095Constants.ClockStateOffset + 2] = (byte)_clockState;
    }

    private void LoadClockState(ReadOnlySpan<byte> data)
    {
        _clockPauseRequest = data[Sh7095Constants.ClockStateOffset + 1] != 0;
        _clockState = (Sh7095ClockState)data[Sh7095Constants.ClockStateOffset + 2];
    }

    private static bool CanLoadClockState(ReadOnlySpan<byte> data)
    {
        if (data[Sh7095Constants.ClockStateOffset] is < 4 or > 6 || data[Sh7095Constants.ClockStateOffset + 1] > 1
            || data[Sh7095Constants.ClockStateOffset + 2] > 2 || data[Sh7095Constants.ClockStateOffset + 3] != 0) return false;
        var state = (Sh7095ClockState)data[Sh7095Constants.ClockStateOffset + 2];
        var power = (Sh7095PowerState)data[Sh7095Constants.PowerStateOffset];
        return state == Sh7095ClockState.Running
            || state == Sh7095ClockState.Paused && power == Sh7095PowerState.Standby
            || state == Sh7095ClockState.Stabilizing && power == Sh7095PowerState.Stabilizing;
    }
}
