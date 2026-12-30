using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish;

internal sealed partial class SquishBoard
{
    // Signal fonctionnel court à la place du contenu musical externe.
    // La fréquence et la durée ci-dessous ne prétendent pas reproduire
    // les notes ou les séquences musicales du MG-61.
    private void BeginCue()
    {
        _cueTicks = SquishConstants.OscillatorHz / SquishConstants.DividerTickHz;
        _cueStarted = true;
        _tonePhase = 0;
    }

    private short NextSample()
    {
        if (!_cueEnabled || _cueTicks == 0) return 0;
        _tonePhase = (_tonePhase + SquishConstants.OscillatorHz / 16 * 2)
            % (SquishConstants.SampleRate * 2);
        return _tonePhase < SquishConstants.SampleRate
            ? SquishConstants.SpeakerLevel : (short)-SquishConstants.SpeakerLevel;
    }
}
