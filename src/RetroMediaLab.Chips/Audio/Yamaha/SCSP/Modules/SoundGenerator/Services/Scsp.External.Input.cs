namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void MixExternalBlock(Span<int> left, Span<int> right)
    {
        if (_registers.ReadExternalBlock is not { } read) return;
        read(left.Length, out int leadingSilence, out ReadOnlySpan<byte> first, out ReadOnlySpan<byte> second);
        try
        {
            int output = leadingSilence;
            Span<byte> wrapped = stackalloc byte[4];
            for (int segment = 0; segment < 2; segment++)
            {
                ReadOnlySpan<byte> data = segment == 0 ? first : second;
                int contiguousBytes = data.Length & ~3;
                for (int i = 0; i < contiguousBytes; i += 4, output++)
                {
                    left[output] += unchecked((short)((data[i + 1] << 8) | data[i]));
                    right[output] += unchecked((short)((data[i + 3] << 8) | data[i + 2]));
                }
                int tail = data.Length - contiguousBytes;
                if (segment == 0 && tail != 0)
                {
                    data[contiguousBytes..].CopyTo(wrapped);
                    second[..(4 - tail)].CopyTo(wrapped[tail..]);
                    left[output] += unchecked((short)((wrapped[1] << 8) | wrapped[0]));
                    right[output] += unchecked((short)((wrapped[3] << 8) | wrapped[2]));
                    output++;
                    second = second[(4 - tail)..];
                }
            }
        }
        finally { _registers.ReleaseExternalBlock?.Invoke(); }
    }
}
