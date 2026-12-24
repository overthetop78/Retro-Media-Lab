namespace RetroMediaLab.Chips.Audio.Sega.Chip3155641;

public sealed partial class Sega3155641
{
    private readonly byte[] _fifo = new byte[FifoCapacity];
    private readonly int[] _x = new int[FilterOrder], _y = new int[FilterOrder];
    private int _head, _count;
    private DecoderPhase _phase = DecoderPhase.Start;
    private int _samplePosition, _sample, _decoderState;
    private int _nibbles, _silence, _rate, _high = 1, _cache, _control;
    private int _lastOutput, _gain = DefaultGain, _sampleRate = DefaultSampleRate, _stepSamples;
    private FilterMode _filterMode;
    private int _filterA0, _filterA1, _filterGain;
    private uint _masterClock;
    private long _nextSampleTick;
    private bool _irq;

}
