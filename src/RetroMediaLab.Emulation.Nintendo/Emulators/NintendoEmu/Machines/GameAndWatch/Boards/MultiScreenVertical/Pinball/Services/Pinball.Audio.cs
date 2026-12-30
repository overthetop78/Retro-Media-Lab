using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Pinball.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Pinball;

internal sealed partial class PinballBoard
{
    // Signal fonctionnel court à la place du contenu musical externe.
    // La fréquence et la durée ci-dessous ne prétendent pas reproduire
    // les notes ou les séquences musicales du PB-59.
    private void BeginCue()
    {
        _cueTicks = PinballConstants.OscillatorHz / PinballConstants.DividerTickHz;
        _cueStarted = true;
        _tonePhase = 0;
    }

    private short NextSample()
    {
        if (!_cueEnabled || _cueTicks == 0) return 0;
        _tonePhase = (_tonePhase + PinballConstants.OscillatorHz / 16 * 2)
            % (PinballConstants.SampleRate * 2);
        return _tonePhase < PinballConstants.SampleRate
            ? PinballConstants.SpeakerLevel : (short)-PinballConstants.SpeakerLevel;
    }
}
