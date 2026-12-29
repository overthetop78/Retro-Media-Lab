using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

internal abstract partial class M5881xModel
{
    private void RenderAudio()
    {
        for (var index = 0; index < _audio.Length; index++)
        {
            var value = Tone(ref _wallAudio, ref _wallPhase, M5881xAudioConstants.WallFrequency,
                M5881xAudioConstants.WallSamples, M5881xAudioConstants.CollisionAmplitude)
                + Tone(ref _scoreAudio, ref _scorePhase, M5881xAudioConstants.ScoreFrequency,
                    M5881xAudioConstants.ScoreSamples, M5881xAudioConstants.ScoreAmplitude)
                + Tone(ref _paddleAudio, ref _paddlePhase, M5881xAudioConstants.PaddleFrequency,
                    M5881xAudioConstants.PaddleSamples, M5881xAudioConstants.CollisionAmplitude);
            _audio[index] = (short)Math.Clamp(value, short.MinValue, short.MaxValue);
        }
    }

    /// <summary>Produit un signal rectangulaire sans fichier audio ni allocation.</summary>
    private static int Tone(ref int position, ref int phase, int frequency, int samples, int amplitude)
    {
        if (position < 0) return 0;
        if (position == 0) phase = 0;
        var value = phase < M5881xConstants.SampleRate / 2 ? amplitude : -amplitude;
        phase += frequency;
        if (phase >= M5881xConstants.SampleRate) phase -= M5881xConstants.SampleRate;
        if (++position == samples) position = -1;
        return value;
    }
}
