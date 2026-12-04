namespace RetroMediaLab.Chips.Audio.Sega.PicoAdpcm;

public sealed partial class PicoAdpcm
{
    public int DecodedSample => _sample;

    private int RenderSample()
    {
        // Slave underflow holds the previous sample. Stream parsing resumes when data arrives.
        while (_samplePosition <= 0 && _count > 0)
        {
            if (_silence > 0)
            {
                _silence--;
                _sample = 0;
                _samplePosition += _stepSamples * 256;
            }
            else if (_nibbles > 0)
            {
                _nibbles--;
                if (_high != 0) _cache = Pop(); else _cache <<= 4;
                _high ^= 1;
                int nibble = (_cache >> 4) & 15;
                _sample += StepDeltas[_decoderState * 16 + nibble];
                _decoderState = Math.Clamp(_decoderState + StateDeltas[nibble], 0, 15);
                _samplePosition += _stepSamples * _rate;
            }
            else if (_phase == Start)
            {
                if (_fifo[_head] == 0) Pop(); else _phase = Header;
            }
            else if (_phase == Header)
            {
                int value = Pop();
                _nibbles = _silence = _rate = 0;
                _high = 1;
                if (value == 0)
                {
                    // Preserve the upstream slave-stream odd-byte terminator handling.
                    if (_count == 1) Pop();
                    _phase = Start;
                }
                else switch (value >> 6)
                {
                    case 0: _silence = (value & 63) + 1; break;
                    case 1: _rate = (value & 63) + 1; _nibbles = 256; break;
                    case 2: _rate = (value & 63) + 1; _phase = CountHeader; break;
                }
            }
            else if (_phase == CountHeader)
            {
                _nibbles = Pop() + 1;
                _phase = Header;
            }
        }
        int sample = Math.Clamp(_gain * _sample, -16384, 16383);
        if (_samplePosition > 0) _samplePosition -= 1 << 16;
        return ApplyFilter(sample);
    }
}
