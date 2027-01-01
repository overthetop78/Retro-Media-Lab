using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.CrystalScreen.BalloonFight.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.CrystalScreen.BalloonFight;

internal sealed partial class BalloonFightBoard
{
    private void ResetGame()
    {
        Array.Clear(_lcdCharge); Array.Clear(_frameSegments); Array.Clear(_visibleSegments);
        _frameL = _frameX = _visibleL = _visibleX = _oscillatorPhase = 0;
        _elapsedSamples = 0; _chip.Reset();
        var budget = BalloonFightConstants.OscillatorHz;
        // Première lecture S1 après l’initialisation BF-803 (programme local BF-107) (2 740 ticks).
        while (_chip.ProgramCounter != 0x465)
        {
            _chip.Advance(1);
            if (--budget == 0) throw new InvalidOperationException("BF-803 (programme local BF-107) : initialisation non terminée.");
        }
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
        _dirty = true;
    }
    private void AdvanceGame()
    {
        _chip.SetWakeup(_pad != 0 || (_panel & 11) != 0);
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _oscillatorPhase += BalloonFightConstants.OscillatorHz;
            var ticks = _oscillatorPhase / BalloonFightConstants.SampleRate;
            _oscillatorPhase %= BalloonFightConstants.SampleRate;
            if (ticks != 0) _chip.Advance(ticks);
            _audio[sample] = NextSample();
        }
        _elapsedSamples += _audio.Length;
        if (!_frameSegments.AsSpan().SequenceEqual(_visibleSegments) || _frameL != _visibleL || _frameX != _visibleX) _dirty = true;
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
    }
}
