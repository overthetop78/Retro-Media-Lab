using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.MickeyMouse.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.MickeyMouse;

internal sealed partial class MickeyMouseBoard
{
    private void ResetGame()
    {
        Array.Clear(_frameSegments); Array.Clear(_visibleSegments);
        _frameL = _frameX = _visibleL = _visibleX = _oscillatorPhase = 0;
        _elapsedSamples = 0; _chip.Reset();
        var budget = MickeyMouseConstants.OscillatorHz;
        // Première lecture des commandes après l’initialisation DC-95.
        while (_chip.ProgramCounter != 0xc73)
        {
            _chip.Advance(1);
            if (--budget == 0) throw new InvalidOperationException("DC-95 : initialisation non terminée.");
        }
        _chip.CaptureDataMemory().AsSpan(96, 32).CopyTo(_frameSegments);
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
        _dirty = true;
    }
    private void AdvanceGame()
    {
        _chip.SetWakeup(_pad != 0 || (_panel & 23) != 0);
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _oscillatorPhase += MickeyMouseConstants.OscillatorHz;
            var ticks = _oscillatorPhase / MickeyMouseConstants.SampleRate;
            _oscillatorPhase %= MickeyMouseConstants.SampleRate;
            if (ticks != 0) _chip.Advance(ticks);
            _audio[sample] = NextSample();
        }
        _elapsedSamples += _audio.Length;
        if (!_frameSegments.AsSpan().SequenceEqual(_visibleSegments) || _frameL != _visibleL || _frameX != _visibleX) _dirty = true;
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
    }
}
