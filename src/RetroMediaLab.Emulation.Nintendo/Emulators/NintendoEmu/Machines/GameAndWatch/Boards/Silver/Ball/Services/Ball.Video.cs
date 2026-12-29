using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball;
internal sealed partial class BallBoard
{
    private void RenderVideo()
    {
        if (!_dirty) return;
        _display.Clear();
        var value = _mode is BallMode.SettingClock or BallMode.Clock
            ? ((_clockSeconds / 3600 == 0 ? 12 : _clockSeconds / 3600) * 100 + _clockSeconds / 60 % 60)
            : _mode == BallMode.BestScore ? (_gameB ? _bestB : _bestA) : _score;
        for (var digit = 3; digit >= 0; digit--) { _display.Digit(digit, value % 10); value /= 10; }
        if (_mode == BallMode.SettingClock) _display.ShowGameShapes();
        else
        {
            _display.Show("5.3.0");
            foreach (var segment in BallGameTables.PoseSegments[_pose]) _display.Show(segment);
            for (var ball = 0; ball < 3; ball++)
            {
                var place = _positions[ball];
                if (place >= 0 && place < BallGameTables.BallSegments[ball].Length)
                    _display.Show(BallGameTables.BallSegments[ball][place]);
            }
            if (_mode == BallMode.Playing && Period(_score, _gameB) < 7 && _lastMoved >= 0)
                _display.Show(BallGameTables.BallSegments[_lastMoved][_previousPlace]);
        }
        _display.Render(); _dirty = false;
    }
}
