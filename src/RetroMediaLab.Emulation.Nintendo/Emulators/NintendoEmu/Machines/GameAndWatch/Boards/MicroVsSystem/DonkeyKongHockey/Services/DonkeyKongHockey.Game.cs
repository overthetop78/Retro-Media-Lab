using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.DonkeyKongHockey.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.DonkeyKongHockey;

internal sealed partial class DonkeyKongHockeyBoard
{
    private void ResetGame()
    {
        Array.Clear(_frameSegments); Array.Clear(_visibleSegments);
        _frameL = _frameX = _visibleL = _visibleX = _oscillatorPhase = 0;
        _elapsedSamples = 0; _chip.Reset();
        var budget = DonkeyKongHockeyConstants.OscillatorHz;
        // Première lecture des commandes après l’initialisation HK-303.
        while (_chip.ProgramCounter != 0xc6e)
        {
            _chip.Advance(1);
            if (--budget == 0) throw new InvalidOperationException("HK-303 : initialisation non terminée.");
        }
        _chip.CaptureDataMemory().AsSpan(96, 32).CopyTo(_frameSegments);
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
        _dirty = true;
    }
    private void AdvanceGame()
    {
        _chip.SetWakeup(_pad != 0 || _pad2 != 0 || (_panel & 23) != 0);
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _oscillatorPhase += DonkeyKongHockeyConstants.OscillatorHz;
            var ticks = _oscillatorPhase / DonkeyKongHockeyConstants.SampleRate;
            _oscillatorPhase %= DonkeyKongHockeyConstants.SampleRate;
            if (ticks != 0) _chip.Advance(ticks);
            _audio[sample] = NextSample();
        }
        _elapsedSamples += _audio.Length;
        if (!_frameSegments.AsSpan().SequenceEqual(_visibleSegments) || _frameL != _visibleL || _frameX != _visibleX) _dirty = true;
        _frameSegments.CopyTo(_visibleSegments, 0); _visibleL = _frameL; _visibleX = _frameX;
    }
}
