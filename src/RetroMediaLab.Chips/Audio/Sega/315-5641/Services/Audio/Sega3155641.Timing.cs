namespace RetroMediaLab.Chips.Audio.Sega.Chip3155641;

public sealed partial class Sega3155641
{
    public void Update(uint cycles)
    {
        if (_masterClock == 0) throw new InvalidOperationException();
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
            if (_count != oldCount && _count < FifoInterruptThreshold && (_control & InterruptEnableBit) != 0) SetInterrupt(true);
        }
    }

    public void EndFrame(uint cycles)
    {
        Update(cycles);
        _nextSampleTick -= (long)cycles * _sampleRate;
    }
}
