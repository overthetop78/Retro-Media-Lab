using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Chef.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Chef;

internal sealed partial class ChefBoard
{

    private void ResetRound()
    {
        _pose = 2; _foodLoop = _catCounter = _catPose = _mousePose = _tossFrames = 0; _catHolding = false;
        for (var lane = 0; lane < 4; lane++) { _foodRows[lane] = lane < (_gameB ? 4 : 3) ? 2 : 0; _foodDirections[lane] = 1; _foodLimits[lane] = 3 + RandomChoice(3); }
    }
    private int StepMilliseconds() => Math.Max(140, 240 - _score % 100 * 9 / 10 - _score / 100 * 10);
    private void Toss(int lane)
    {
        if (_foodRows[lane] != 1 || _foodDirections[lane] != -1) return;
        _foodDirections[lane] = 1; _foodLimits[lane] = 3 + RandomChoice(3);
        if (_pose == lane + 1) { _foodRows[lane] = 2; _tossFrames = Math.Max(1, StepMilliseconds() * 60 / 1000); AddPoints(1); }
    }
    private void MovePlayer(uint pressed)
    {
        var previousPose = _pose;
        if (_foodRows[_pose - 1] == 1 && _foodDirections[_pose - 1] == -1) Toss(_pose - 1);
        if ((pressed & 1) != 0) _pose = Math.Max(1, _pose - 1);
        else if ((pressed & 2) != 0) _pose = Math.Min(4, _pose + 1);
        _dirty |= _pose != previousPose;
    }
    private void AnimateGame() { if (_tossFrames > 0 && --_tossFrames == 0) _dirty = true; }
    private void TickGame()
    {
        ReadOnlySpan<int> order = [0,2,1,3]; var lane = order[_foodLoop]; _foodLoop = (_foodLoop + 1) % (_gameB ? 4 : 3);
        if (lane == 0 && _foodRows[0] == 3 && _catPose == 1) { _catHolding = true; _catCounter = 0; }
        if (!(lane == 0 && _catHolding))
        {
            if (_foodRows[lane] == _foodLimits[lane])
            {
                if (_foodLimits[lane] == 1 && _pose != lane + 1) { _mousePose = lane + 1; Miss(130); return; }
                if (_foodDirections[lane] == 1) { _foodDirections[lane] = -1; _foodLimits[lane] = 1; }
                else Toss(lane);
            }
            else _foodRows[lane] += _foodDirections[lane];
        }
        for (var other = 0; other < (_gameB ? 4 : 3); other++)
            if (other != lane && _pose == other + 1 && _foodRows[other] == 1 && _foodDirections[other] == -1) Toss(other);
        if (_catPose == 1)
        {
            if (!_catHolding && _catCounter >= 3 && RandomChoice(6) == 0 && _foodRows[0] != 3 || _catHolding && _catCounter >= 4 && _foodLoop == 2 && RandomChoice(3) == 0)
            { _catPose = 0; if (_catHolding) { _catHolding = false; _foodDirections[0] = -1; _foodLimits[0] = 1; _catCounter = 0; } }
        }
        else if (_catCounter >= 4 && RandomChoice(8) == 0) { _catPose = 1; _catCounter = 0; if (_foodRows[0] == 3) _catHolding = true; }
        _catCounter++; Tone(2048, 20);
    }
    private void DrawGame()
    {
        _display.Show("player" + _pose + "1"); _display.Show("player" + _pose + (_tossFrames > 0 ? "3" : "2"));
        for (var lane = 0; lane < (_gameB ? 4 : 3); lane++) if (_foodRows[lane] > 0 && !(lane == 0 && _catHolding)) _display.Show("food" + (lane + 1) + _foodRows[lane]);
        _display.Show("cat" + _catPose); _display.Show("alarm1");
        _display.Show("mouse" + (_mode == ChefMode.Miss ? Math.Min(5, _mousePose + (130 - _phaseFrames) / 11) : 0));
    }
}
