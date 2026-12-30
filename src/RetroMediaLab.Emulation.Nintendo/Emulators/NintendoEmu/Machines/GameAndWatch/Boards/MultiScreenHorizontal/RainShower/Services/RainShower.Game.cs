using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.RainShower.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.RainShower;

internal sealed partial class RainShowerBoard
{
    private void ResetGame()
    {
        Array.Clear(_lcdCharge); Array.Clear(_frameSegments); Array.Clear(_visibleSegments);
        _frameL = _frameX = _visibleL = _visibleX = _oscillatorPhase = 0;
        _elapsedSamples = 0; _chip.Reset();
        var budget = RainShowerConstants.OscillatorHz;
        while (_chip.ProgramCounter != 0x43c)
        {
            _chip.Advance(1);
            if (--budget == 0) throw new InvalidOperationException("LP-57 : initialisation non terminée.");
        }
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
        _dirty = true;
    }
    private void AdvanceGame()
    {
        _chip.SetWakeup(_pad != 0 || (_panel & 23) != 0);
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _oscillatorPhase += RainShowerConstants.OscillatorHz;
            var ticks = _oscillatorPhase / RainShowerConstants.SampleRate;
            _oscillatorPhase %= RainShowerConstants.SampleRate;
            if (ticks != 0) _chip.Advance(ticks);
            _audio[sample] = NextSample();
        }
        _elapsedSamples += _audio.Length;
        if (!_frameSegments.AsSpan().SequenceEqual(_visibleSegments) || _frameL != _visibleL || _frameX != _visibleX) _dirty = true;
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
    }
}
