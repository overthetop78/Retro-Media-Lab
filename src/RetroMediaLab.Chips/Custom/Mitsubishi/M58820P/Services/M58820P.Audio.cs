using ChipConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Constants.M58820PConstants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services;

public sealed partial class M58820P
{
    /// <summary>Synthèse fonctionnelle du moteur, des collisions et de la fin de partie ; fréquences non mesurées sur le circuit réel.</summary>
    private void RenderAudio()
    {
        var crashing = _running && (_crashFrames[0] != 0 || Players == 2 && _crashFrames[1] != 0);
        var end = _endToneFrames > 0;
        if (!_running && !end) { Array.Clear(_audio); return; }
        var frequency = end ? ChipConstants.EndFrequency : ChipConstants.MotorFrequency
            + DistanceStep * ChipConstants.GearFrequencyStep / ChipConstants.FixedOne;
        for (var index = 0; index < _audio.Length; index++)
        {
            _audioPhase += frequency;
            if (_audioPhase >= ChipConstants.SampleRate) _audioPhase -= ChipConstants.SampleRate;
            var sample = _audioPhase < ChipConstants.SampleRate / 2 ? ChipConstants.MotorAmplitude : -ChipConstants.MotorAmplitude;
            if (crashing)
            {
                _noise ^= _noise << 13;
                _noise ^= _noise >> 17;
                _noise ^= _noise << 5;
                sample = (_noise & 1) == 0 ? ChipConstants.CrashAmplitude : -ChipConstants.CrashAmplitude;
            }
            _audio[index] = (short)sample;
        }
        if (end) _endToneFrames--;
    }
}
