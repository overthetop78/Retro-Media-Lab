using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.DonkeyKongJr;

internal sealed partial class DonkeyKongJrBoard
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
        // S1 : Jump K4. S2 : Right K1, Up K2, Left K3, Down K4.
        if ((_inputScan & 1) != 0 && (_pad & 16) != 0) value |= 8;
        if ((_inputScan & 2) != 0)
            value |= ((_pad & 1) != 0 ? 4 : 0) | ((_pad & 2) != 0 ? 1 : 0)
                | ((_pad & 4) != 0 ? 2 : 0) | (int)(_pad & 8);
        // S3 : Time, Game B, Game A, Alarm ; ordre RML A puis B.
        if ((_inputScan & 4) != 0)
            value |= (int)(_panel & 1) | ((_panel & 2) != 0 ? 4 : 0)
                | ((_panel & 4) != 0 ? 2 : 0) | ((_panel & 16) != 0 ? 8 : 0);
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
