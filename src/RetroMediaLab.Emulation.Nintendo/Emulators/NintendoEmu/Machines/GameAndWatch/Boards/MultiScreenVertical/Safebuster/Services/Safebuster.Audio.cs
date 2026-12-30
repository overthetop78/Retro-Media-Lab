using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Safebuster.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Safebuster;

internal sealed partial class SafebusterBoard
{
    // Signal fonctionnel court à la place du contenu musical externe.
    // La fréquence et la durée ci-dessous ne prétendent pas reproduire
    // les notes ou les séquences musicales du JB-63.
    private void BeginCue()
    {
        _cueTicks = SafebusterConstants.OscillatorHz / SafebusterConstants.DividerTickHz;
        _cueStarted = true;
        _tonePhase = 0;
    }

    private short NextSample()
    {
        if (!_cueEnabled || _cueTicks == 0) return 0;
        _tonePhase = (_tonePhase + SafebusterConstants.OscillatorHz / 16 * 2)
            % (SafebusterConstants.SampleRate * 2);
        return _tonePhase < SafebusterConstants.SampleRate
            ? SafebusterConstants.SpeakerLevel : (short)-SafebusterConstants.SpeakerLevel;
    }
}
