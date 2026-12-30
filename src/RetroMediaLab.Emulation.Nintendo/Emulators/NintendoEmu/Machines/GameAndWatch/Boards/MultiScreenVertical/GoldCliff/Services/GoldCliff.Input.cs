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
}
