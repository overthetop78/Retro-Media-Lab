using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GoldCliff.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GoldCliff;

internal sealed partial class GoldCliffBoard
{
    // Signal fonctionnel court à la place du contenu musical externe.
    // La fréquence et la durée ci-dessous ne prétendent pas reproduire
    // les notes ou les séquences musicales du MV-64.
    private void BeginCue()
    {
        _cueTicks = GoldCliffConstants.OscillatorHz / GoldCliffConstants.DividerTickHz;
        _cueStarted = true;
        _tonePhase = 0;
    }

    private short NextSample()
    {
        if (!_cueEnabled || _cueTicks == 0) return 0;
        _tonePhase = (_tonePhase + GoldCliffConstants.OscillatorHz / 16 * 2)
            % (GoldCliffConstants.SampleRate * 2);
        return _tonePhase < GoldCliffConstants.SampleRate
            ? GoldCliffConstants.SpeakerLevel : (short)-GoldCliffConstants.SpeakerLevel;
    }
}
