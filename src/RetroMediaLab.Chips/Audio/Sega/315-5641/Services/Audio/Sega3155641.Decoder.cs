namespace RetroMediaLab.Chips.Audio.Sega.Chip3155641;

public sealed partial class Sega3155641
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
                _samplePosition += _stepSamples * SilenceStepClocks;
            }
            else if (_nibbles > 0)
            {
                _nibbles--;
                if (_high != 0) _cache = Pop(); else _cache <<= NibbleBits;
                _high ^= 1;
                int nibble = (_cache >> NibbleBits) & NibbleMask;
                _sample += StepDeltas[_decoderState * NibbleValueCount + nibble];
                _decoderState = Math.Clamp(_decoderState + StateDeltas[nibble], 0, DecoderStateCount - 1);
                _samplePosition += _stepSamples * _rate;
            }
            else if (_phase == DecoderPhase.Start)
            {
                if (_fifo[_head] == 0) Pop(); else _phase = DecoderPhase.Header;
            }
            else if (_phase == DecoderPhase.Header)
            {
                int value = Pop();
                _nibbles = _silence = _rate = 0;
                _high = 1;
                if (value == 0)
                {
                    // Preserve the upstream slave-stream odd-byte terminator handling.
                    if (_count == 1) Pop();
                    _phase = DecoderPhase.Start;
                }
                else switch ((BlockType)(value >> BlockParameterBits))
                {
                    case BlockType.Silence: _silence = (value & BlockParameterMask) + 1; break;
                    case BlockType.FixedLength: _rate = (value & BlockParameterMask) + 1; _nibbles = FixedBlockNibbles; break;
                    case BlockType.VariableLength: _rate = (value & BlockParameterMask) + 1; _phase = DecoderPhase.CountHeader; break;
                }
            }
            else if (_phase == DecoderPhase.CountHeader)
            {
                _nibbles = Pop() + 1;
                _phase = DecoderPhase.Header;
            }
        }
        int sample = Math.Clamp(_gain * _sample, MinimumOutputSample, MaximumOutputSample);
        if (_samplePosition > 0) _samplePosition -= 1 << SampleFractionBits;
        return ApplyFilter(sample);
    }
}
