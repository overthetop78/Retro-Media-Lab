using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.Common.Resampling;

public sealed partial class BandLimitedBuffer
{
    public BandLimitedBuffer(int sampleCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sampleCount);
        _left = new int[checked(sampleCount + BufferExtra)];
        _right = new int[_left.Length];
        Clear();
    }

    public int SamplesAvailable => (int)(_offset >> TimeBits);

    public void SetRates(double clockRate, double sampleRate)
    {
        if (!double.IsFinite(clockRate) || clockRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(clockRate));
        if (!double.IsFinite(sampleRate) || sampleRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(sampleRate));
        double factor = TimeUnit * sampleRate / clockRate;
        if (!double.IsFinite(factor) || factor <= 0 || factor >= ulong.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(sampleRate));
        _factor = (ulong)factor;
        if (_factor < factor) _factor++;
    }

    public void Clear()
    {
        _offset = _factor / 2;
        _integratorLeft = _integratorRight = 0;
        Array.Clear(_left);
        Array.Clear(_right);
    }

    public int ClocksNeeded(int samples)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(samples);
        ulong needed = (ulong)samples * TimeUnit;
        return needed < _offset ? 0 : (int)((needed - _offset + _factor - 1) / _factor);
    }

    public void EndFrame(uint clocks) => _offset = unchecked(_offset + clocks * _factor);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddDelta(uint time, int left, int right)
    {
        if ((left | right) == 0) return;
        uint position = unchecked((uint)((time * _factor + _offset) >> 32));
        int phase = (int)(position >> 15 & 31);
        int interpolation = (int)(position & (DeltaUnit - 1));
        int index = (int)(position >> 20);
        int forward = phase * 8;
        int reverse = (32 - phase) * 8;
        int leftNext = unchecked(left * interpolation) >> DeltaBits;
        int rightNext = unchecked(right * interpolation) >> DeltaBits;
        left -= leftNext;
        right -= rightNext;
        var steps = Steps;
        for (int i = 0; i < 8; i++)
        {
            int a = steps[forward + i];
            int b = steps[forward + 8 + i];
            int c = steps[reverse + 7 - i];
            int d = steps[reverse - 1 - i];
            unchecked
            {
                _left[index + i] += a * left + b * leftNext;
                _right[index + i] += a * right + b * rightNext;
                _left[index + 8 + i] += c * left + d * leftNext;
                _right[index + 8 + i] += c * right + d * rightNext;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddDeltaFast(uint time, int left, int right)
    {
        if ((left | right) == 0) return;
        uint position = unchecked((uint)((time * _factor + _offset) >> 32));
        int interpolation = (int)(position >> 5 & (DeltaUnit - 1));
        int index = (int)(position >> 20);
        unchecked
        {
            int next = left * interpolation;
            _left[index + 7] += left * DeltaUnit - next;
            _left[index + 8] += next;
            next = right * interpolation;
            _right[index + 7] += right * DeltaUnit - next;
            _right[index + 8] += next;
        }
    }

    public int ReadSamples(Span<short> output, int count) => MixSamples([], output, count);

    public int MixSamples(ReadOnlySpan<BandLimitedBuffer> others, Span<short> output, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count > SamplesAvailable || count > output.Length / 2)
            throw new ArgumentOutOfRangeException(nameof(count));
        foreach (var other in others)
            if (count > other.SamplesAvailable) throw new ArgumentOutOfRangeException(nameof(count));
        int left = _integratorLeft;
        int right = _integratorRight;
        for (int i = 0; i < count; i++)
        {
            int sampleLeft = left >> DeltaBits;
            int sampleRight = right >> DeltaBits;
            unchecked
            {
                left += _left[i];
                right += _right[i];
                foreach (var other in others)
                {
                    left += other._left[i];
                    right += other._right[i];
                }
                sampleLeft = Math.Clamp(sampleLeft, short.MinValue, short.MaxValue);
                sampleRight = Math.Clamp(sampleRight, short.MinValue, short.MaxValue);
                output[i * 2] = (short)sampleLeft;
                output[i * 2 + 1] = (short)sampleRight;
                left -= sampleLeft << 6;
                right -= sampleRight << 6;
            }
        }
        _integratorLeft = left;
        _integratorRight = right;
        RemoveSamples(count);
        foreach (var other in others) other.RemoveSamples(count);
        return count;
    }

    private void RemoveSamples(int count)
    {
        int remaining = SamplesAvailable + BufferExtra - count;
        _offset -= (ulong)count * TimeUnit;
        _left.AsSpan(count, remaining).CopyTo(_left);
        _right.AsSpan(count, remaining).CopyTo(_right);
        _left.AsSpan(remaining, count).Clear();
        _right.AsSpan(remaining, count).Clear();
    }
}
