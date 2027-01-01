using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.CrabGrab.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.CrabGrab;

internal sealed partial class CrabGrabBoard
{
    private void ResetGame()
    {
        Array.Clear(_lcdCharge); Array.Clear(_frameSegments); Array.Clear(_visibleSegments);
        _frameL = _frameX = _visibleL = _visibleX = _oscillatorPhase = 0;
        _elapsedSamples = 0; _chip.Reset();
        var budget = CrabGrabConstants.OscillatorHz;
        // Première lecture S2 après l’initialisation UD-202 (974 ticks).
        while (_chip.ProgramCounter != 0x535)
        {
            _chip.Advance(1);
            if (--budget == 0) throw new InvalidOperationException("UD-202 : initialisation non terminée.");
        }
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
        _dirty = true;
    }
    private void AdvanceGame()
    {
        _chip.SetWakeup(_pad != 0 || (_panel & 23) != 0);
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _oscillatorPhase += CrabGrabConstants.OscillatorHz;
            var ticks = _oscillatorPhase / CrabGrabConstants.SampleRate;
            _oscillatorPhase %= CrabGrabConstants.SampleRate;
            if (ticks != 0) _chip.Advance(ticks);
            _audio[sample] = NextSample();
        }
        _elapsedSamples += _audio.Length;
        if (!_frameSegments.AsSpan().SequenceEqual(_visibleSegments) || _frameL != _visibleL || _frameX != _visibleX) _dirty = true;
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
    }
}
