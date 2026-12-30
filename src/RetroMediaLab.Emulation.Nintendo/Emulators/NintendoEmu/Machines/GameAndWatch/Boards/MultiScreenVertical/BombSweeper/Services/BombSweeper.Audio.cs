using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper;

internal sealed partial class BombSweeperBoard
{
    // Signal fonctionnel court à la place du contenu musical externe.
    // La fréquence et la durée ci-dessous ne prétendent pas reproduire
    // les notes ou les séquences musicales du BD-62.
    private void BeginCue()
    {
        _cueTicks = BombSweeperConstants.OscillatorHz / BombSweeperConstants.DividerTickHz;
        _cueStarted = true;
        _tonePhase = 0;
    }

    private short NextSample()
    {
        if (!_cueEnabled || _cueTicks == 0) return 0;
        _tonePhase = (_tonePhase + BombSweeperConstants.OscillatorHz / 16 * 2)
            % (BombSweeperConstants.SampleRate * 2);
        return _tonePhase < BombSweeperConstants.SampleRate
            ? BombSweeperConstants.SpeakerLevel : (short)-BombSweeperConstants.SpeakerLevel;
    }
}
