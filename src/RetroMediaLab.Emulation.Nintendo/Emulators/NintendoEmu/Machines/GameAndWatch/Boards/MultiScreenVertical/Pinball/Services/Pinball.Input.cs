using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Pinball;

internal sealed partial class PinballBoard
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
        // S1 : bouton droit K2, bouton gauche K3. Les commandes RML
        // restent Left/Right ; le lance-bille partage le bouton droit.
        if ((_inputScan & 1) != 0)
            value |= ((_pad & 1) != 0 ? 4 : 0) | ((_pad & 2) != 0 ? 2 : 0);
        // S2 : Time, Game B, Game A, Alarm. ACL reste une entrée distincte.
        if ((_inputScan & 2) != 0)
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
        if (bank < 2) _frameSegments[bank * 16 + cell] = commons;
        else if (cell == 0) _frameL = commons;
        else _frameX = commons;
    }
}
