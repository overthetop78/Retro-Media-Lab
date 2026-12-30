namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Safebuster;

internal sealed partial class SafebusterBoard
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
        // S1 : gauche K1, droite K2.
        if ((_inputScan & 1) != 0)
            value |= (int)(_pad & 3);
        // S2 : Time, Game B, Game A, Alarm. ACL reste une entrée distincte.
        if ((_inputScan & 2) != 0)
            value |= (int)(_panel & 7) | ((_panel & 16) != 0 ? 8 : 0);
        return value;
    }
}
