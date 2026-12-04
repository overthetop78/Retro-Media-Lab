namespace RetroMediaLab.Chips.Audio.Sega.PicoAdpcm;

public sealed partial class PicoAdpcm
{
    public void Update(uint cycles)
    {
        if (_masterClock == 0) throw new InvalidOperationException("Configure the audio clock first.");
        long target = (long)cycles * _sampleRate;
        while (_nextSampleTick < target)
        {
            int oldCount = _count;
            int value = RenderSample();
            if (value != _lastOutput)
            {
                _output.AddDeltaFast((uint)(_nextSampleTick / _sampleRate), value - _lastOutput, value - _lastOutput);
                _lastOutput = value;
            }
            _nextSampleTick += _masterClock;
            if (_count != oldCount && _count < 16 && (_control & 0x4000) != 0) SetInterrupt(true);
        }
    }

    public void EndFrame(uint cycles)
    {
        Update(cycles);
        _nextSampleTick -= (long)cycles * _sampleRate;
    }
}
