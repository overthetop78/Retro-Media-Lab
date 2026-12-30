using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack;

internal sealed partial class BlackJackBoard
{
    // Signal fonctionnel court à la place du contenu musical externe.
    // La fréquence et la durée ci-dessous ne prétendent pas reproduire
    // les notes ou les séquences musicales du BJ-60.
    private void BeginCue()
    {
        _cueTicks = BlackJackConstants.OscillatorHz / BlackJackConstants.DividerTickHz;
        _cueStarted = true;
        _tonePhase = 0;
    }

    private short NextSample()
    {
        if (!_cueEnabled || _cueTicks == 0) return 0;
        _tonePhase = (_tonePhase + BlackJackConstants.OscillatorHz / 16 * 2)
            % (BlackJackConstants.SampleRate * 2);
        return _tonePhase < BlackJackConstants.SampleRate
            ? BlackJackConstants.SpeakerLevel : (short)-BlackJackConstants.SpeakerLevel;
    }
}
