using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.SpitballSparky;

internal sealed partial class SpitballSparkyBoard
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
        // S1 : gauche = K1, droite = K2, souffle = K3.
        if ((_inputScan & 1) != 0)
            value |= (int)(_pad & 7);
        // S2 : Time, Game B, Game A, Alarm ; ACL est séparé.
        if ((_inputScan & 2) != 0)
            value |= (int)(_panel & 1) | ((_panel & 4) != 0 ? 2 : 0)
                | ((_panel & 2) != 0 ? 4 : 0) | ((_panel & 16) != 0 ? 8 : 0);
        return value;
    }
    byte ISm51xPins.ReadK() => (byte)ReadButtons();
    bool ISm51xPins.ReadBA() => true;
    bool ISm51xPins.ReadB() => true;
    void ISm51xPins.WriteS(byte value) => _inputScan = value;
    void ISm51xPins.WriteR(byte value) => _rPins = value;

}
