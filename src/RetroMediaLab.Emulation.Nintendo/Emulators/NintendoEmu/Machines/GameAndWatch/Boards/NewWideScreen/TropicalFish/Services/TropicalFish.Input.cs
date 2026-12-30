using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.TropicalFish;

internal sealed partial class TropicalFishBoard
{
    private void HandleButtons()
    {
        if ((_panel & ~_previousPanel & 8) != 0)
        {
            var pad = _pad;
            var panel = _panel;
            Reset(false);
            _pad = pad;
            _panel = panel;
        }
        _previousPanel = _panel;
    }

    private int ReadButtons()
    {
        var value = 0;
        // S1 : gauche et droite.
        if ((_inputScan & 1) != 0) value |= (int)(_pad & 3);
        // S2 : Time, Game A, Game B, Alarm ; ACL est séparé.
        if ((_inputScan & 2) != 0)
            value |= (int)(_panel & 7) | ((_panel & 16) != 0 ? 8 : 0);
        return value;
    }
    byte ISm51xPins.ReadK() => (byte)ReadButtons();
    bool ISm51xPins.ReadBA() => true;
    bool ISm51xPins.ReadB() => true;
    void ISm51xPins.WriteS(byte value) => _inputScan = value;
    void ISm51xPins.WriteR(byte value) => _rPins = value;

}
