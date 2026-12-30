using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.RainShower;

internal sealed partial class RainShowerBoard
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
        // S1 : Time et déplacement de la corde L/R.
        if ((_inputScan & 1) != 0)
            value |= ((_panel & 1) != 0 ? 2 : 0) | ((_pad & 16) != 0 ? 4 : 0);
        // S2 : Game B, Game A, Alarm ; ACL est séparé.
        if ((_inputScan & 2) != 0)
            value |= ((_panel & 2) != 0 ? 4 : 0) | ((_panel & 4) != 0 ? 2 : 0)
                | ((_panel & 16) != 0 ? 8 : 0);
        // S3 : droite, haut, gauche, bas.
        if ((_inputScan & 4) != 0)
            value |= ((_pad & 1) != 0 ? 4 : 0) | ((_pad & 2) != 0 ? 1 : 0)
                | ((_pad & 4) != 0 ? 2 : 0) | ((_pad & 8) != 0 ? 8 : 0);
        return value;
    }
    byte ISm51xPins.ReadK() => (byte)ReadButtons();
    bool ISm51xPins.ReadBA() => true;
    bool ISm51xPins.ReadB() => true;
    void ISm51xPins.WriteS(byte value) => _inputScan = value;
    void ISm51xPins.WriteR(byte value) => _rPins = value;

}
