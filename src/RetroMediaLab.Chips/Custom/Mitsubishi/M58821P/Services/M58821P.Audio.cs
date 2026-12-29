using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Constants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Services;

public sealed partial class M58821P
{
    private void Tone(int frequency) { _toneFrequency = frequency; _toneSamples = M58821PConstants.ToneSamples; }
    private void GenerateAudio()
    {
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            if (_toneSamples == 0) { _audio[sample] = 0; continue; }
            _toneSamples--; _tonePhase += _toneFrequency * 2;
            if (_tonePhase >= M58821PConstants.SampleRate) _tonePhase -= M58821PConstants.SampleRate;
            _audio[sample] = (short)(_tonePhase < M58821PConstants.SampleRate / 2 ? M58821PConstants.ToneAmplitude : -M58821PConstants.ToneAmplitude);
        }
    }
}
