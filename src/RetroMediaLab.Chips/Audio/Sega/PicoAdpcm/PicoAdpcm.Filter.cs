namespace RetroMediaLab.Chips.Audio.Sega.PicoAdpcm;

public sealed partial class PicoAdpcm
{
    private int ApplyFilter(int sample)
    {
        if (_filterA0 == 0) return sample;
        unchecked
        {
            _x[0] = _x[1];
            _x[1] = _x[2];
            _x[2] = sample * _filterGain;
            _y[0] = _y[1];
            _y[1] = _y[2];
            _y[2] = (_x[0] + 2 * _x[1] + _x[2] + _y[0] * _filterA1 + _y[1] * _filterA0) >> 16;
            return _y[2];
        }
    }

    private void ConfigureFilter()
    {
        int cutoff = _filterIndex switch { 1 => 3000, 2 => 4500, 3 => 7500, _ => 0 };
        if (cutoff == 0 || cutoff >= _sampleRate / 2)
        {
            _filterA0 = _filterA1 = _filterGain = 0;
            return;
        }
        double a = 1 / Math.Tan(Math.PI * cutoff / _sampleRate), square = a * a;
        double gain = 1 / (1 + Math.Sqrt(2) * a + square);
        _filterGain = (int)(gain * 65536);
        _filterA0 = (int)(2 * (square - 1) * gain * 65536);
        _filterA1 = (int)(-(1 - Math.Sqrt(2) * a + square) * gain * 65536);
    }
}
