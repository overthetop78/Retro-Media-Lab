using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Zelda.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Zelda;

internal sealed partial class ZeldaBoard
{
    // Signal fonctionnel court à la place du contenu musical externe.
    // La fréquence et la durée ci-dessous ne prétendent pas reproduire
    // les notes ou les séquences musicales du ZL-65.
    private void BeginCue()
    {
        _cueTicks = ZeldaConstants.OscillatorHz / ZeldaConstants.DividerTickHz;
        _cueStarted = true;
        _tonePhase = 0;
    }

    private short NextSample()
    {
        if (!_cueEnabled || _cueTicks == 0) return 0;
        _tonePhase = (_tonePhase + ZeldaConstants.OscillatorHz / 16 * 2)
            % (ZeldaConstants.SampleRate * 2);
        return _tonePhase < ZeldaConstants.SampleRate
            ? ZeldaConstants.SpeakerLevel : (short)-ZeldaConstants.SpeakerLevel;
    }
}
