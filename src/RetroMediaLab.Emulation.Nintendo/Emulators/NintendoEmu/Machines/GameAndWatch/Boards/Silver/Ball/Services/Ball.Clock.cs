using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball;
internal sealed partial class BallBoard
{
    internal int ReadClockSeconds() => _clockSeconds;
    private void WriteClockSeconds(int seconds)
    {
        if (seconds is < 0 or >= BallClockConstants.SecondsPerCycle) throw new InvalidDataException();
        _clockSeconds = seconds; _dirty = true;
    }
    private void ShowClock()
    {
        _mode = BallMode.Clock; _positions[0] = _positions[1] = -1; _positions[2] = 1;
        _directions[2] = 1; _pose = 2; _lastMoved = -1; _dirty = true;
    }
    private void AdvanceClock()
    {
        if (_mode == BallMode.SettingClock || ++_clockFrames < BallConstants.FrameRate) return;
        _clockFrames = 0; _clockSeconds = (_clockSeconds + 1) % BallClockConstants.SecondsPerCycle;
        if (_mode == BallMode.GameOver && --_idleSeconds <= 0) ShowClock();
        if (_mode != BallMode.Clock) return;
        _positions[2] += _directions[2];
        if (_positions[2] >= 12) { _positions[2] = 12; _directions[2] = -1; }
        else if (_positions[2] <= 1) { _positions[2] = 1; _directions[2] = 1; }
        _pose = _positions[2] <= 2 ? 2 : _positions[2] >= 10 ? 0 : 1;
        _dirty = true;
    }
}
