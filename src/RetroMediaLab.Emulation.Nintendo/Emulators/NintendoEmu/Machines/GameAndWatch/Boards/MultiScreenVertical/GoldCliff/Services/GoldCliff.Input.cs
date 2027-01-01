using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GoldCliff;

internal sealed partial class GoldCliffBoard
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
        // S1 : gauche, haut, droite, bas.
        if ((_inputScan & 1) != 0)
            value |= (int)(_pad & 1) | ((_pad & 4) != 0 ? 2 : 0)
                | ((_pad & 2) != 0 ? 4 : 0) | (int)(_pad & 8);
        // S2 : saut. S3 : Time, Continue, Game, Alarm ; ACL est séparé.
        if ((_inputScan & 2) != 0 && (_pad & 16) != 0) value |= 1;
        if ((_inputScan & 4) != 0)
            value |= (int)(_panel & 7) | ((_panel & 16) != 0 ? 8 : 0);
        return value;
    }
    byte ISm51xPins.ReadK() => (byte)ReadButtons();
    bool ISm51xPins.ReadBA() => true;
    bool ISm51xPins.ReadB() => true;
    void ISm51xPins.WriteS(byte value) => _inputScan = value;
    void ISm51xPins.WriteR(byte value) => _rPins = value;
    void ISm51xPins.WriteLcd(int bank, int cell, byte commons)
    {
        if (bank is 0 or 1 or 3)
            _frameSegments[(bank == 3 ? 0 : (bank + 1) * 16) + cell] = commons;
        else if (cell == 0) _frameL = commons;
        else _frameX = commons;
    }
}
